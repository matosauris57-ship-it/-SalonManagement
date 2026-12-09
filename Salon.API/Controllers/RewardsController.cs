using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.API.Looks;
using Salon.API.Rewards;
using Salon.API.Security;
using Salon.Application.UseCases.Access;
using Salon.Application.UseCases.Rewards;
using Salon.Domain.Common;
using Salon.Domain.Entities;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/rewards")]
public class RewardsController : ControllerBase
{
    private readonly RewardService _rewards;
    private readonly VerifyAccessCodeHandler _verify;
    private readonly PublicActionQuota _quota;
    private readonly IWebHostEnvironment _env;

    public RewardsController(
        RewardService rewards,
        VerifyAccessCodeHandler verify,
        PublicActionQuota quota,
        IWebHostEnvironment env)
    {
        _rewards = rewards;
        _verify = verify;
        _quota = quota;
        _env = env;
    }

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicCatalog()
        => Ok(await _rewards.PublicCatalogAsync());

    [HttpGet("public/{id:int}/image")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicImage(int id)
        => await Image(id, publicOnly: true);

    [HttpPost("session")]
    [AllowAnonymous]
    public async Task<IActionResult> Session([FromBody] CodeRequest request)
    {
        if (!Allow(request.Phone, "reward-session", 8))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        var ok = await _verify.TryConsumeAsync(AccessCode.LoyaltyPurpose, request.Phone, request.Code);
        if (!ok)
            return BadRequest(new { error = LoyaltyController.InvalidCode });

        var session = await _rewards.OpenAsync(request.Phone);
        if (session is null)
            return BadRequest(new { error = LoyaltyController.InvalidCode });

        return Ok(session);
    }

    [HttpPost("me")]
    [AllowAnonymous]
    public async Task<IActionResult> Me([FromBody] TokenRequest request)
    {
        var session = await _rewards.ResumeAsync(request.Token);
        if (session is null)
            return BadRequest(new { error = RewardService.SessionExpired });

        return Ok(session);
    }

    [HttpPost("redeem")]
    [AllowAnonymous]
    public async Task<IActionResult> Redeem([FromBody] RedeemRequest request)
    {
        if (!Allow(request.Token, "reward-redeem", 12))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        var session = await _rewards.RedeemAsync(request.Token, request.OfferId);
        return Ok(session);
    }

    [HttpGet("offers")]
    [Authorize]
    [RequirePermission("tienda.ver")]
    public async Task<IActionResult> Offers()
        => Ok(await _rewards.AdminCatalogAsync());

    [HttpGet("offers/{id:int}/image")]
    [Authorize]
    [RequirePermission("tienda.ver")]
    public async Task<IActionResult> OfferImage(int id)
        => await Image(id, publicOnly: false);

    [HttpPost("offers")]
    [Authorize]
    [RequirePermission("tienda.crear")]
    public Task<IActionResult> Create([FromForm] OfferForm form)
        => Save(null, form);

    [HttpPut("offers/{id:int}")]
    [Authorize]
    [RequirePermission("tienda.editar")]
    public Task<IActionResult> Update(int id, [FromForm] OfferForm form)
        => Save(id, form);

    [HttpDelete("offers/{id:int}")]
    [Authorize]
    [RequirePermission("tienda.eliminar")]
    public async Task<IActionResult> Delete(int id)
    {
        var (result, file) = await _rewards.DeleteAsync(id);
        if (file is not null)
            RewardImageFiles.Delete(_env, file);

        return Ok(result);
    }

    [HttpGet("redemptions")]
    [Authorize]
    [RequirePermission("tienda.ver")]
    public async Task<IActionResult> Redemptions()
        => Ok(await _rewards.RecentAsync());

    [HttpPost("redemptions/{id:int}/deliver")]
    [Authorize]
    [RequirePermission("tienda.estado")]
    public async Task<IActionResult> Deliver(int id)
    {
        await _rewards.DeliverAsync(id);
        return Ok();
    }

    [HttpPost("redemptions/{id:int}/cancel")]
    [Authorize]
    [RequirePermission("tienda.estado")]
    public async Task<IActionResult> Cancel(int id)
    {
        await _rewards.CancelAsync(id);
        return Ok();
    }

    private async Task<IActionResult> Save(int? id, OfferForm form)
    {
        string? written = null;
        string? previous = id is null ? null : await _rewards.PreviousImageAsync(id.Value);
        try
        {
            var stored = await StoreAsync(form.Image);
            written = stored?.FileName;
            if (id is null)
            {
                var created = await _rewards.CreateAsync(
                    form.Name, form.Description, form.PointCost, form.IsActive, form.SortOrder,
                    stored?.FileName, stored?.ContentType);
                return Ok(created);
            }

            var updated = await _rewards.UpdateAsync(
                id.Value, form.Name, form.Description, form.PointCost, form.IsActive, form.SortOrder,
                stored?.FileName, stored?.ContentType, form.RemoveImage);

            if (stored is not null || form.RemoveImage)
                RewardImageFiles.Delete(_env, previous);

            return Ok(updated);
        }
        catch
        {
            if (written is not null)
                RewardImageFiles.Delete(_env, written);
            throw;
        }
    }

    private async Task<IActionResult> Image(int id, bool publicOnly)
    {
        var info = await _rewards.ImageAsync(id, publicOnly);
        if (info is null)
            return NotFound();

        var path = RewardImageFiles.SafePath(_env, info.Value.FileName);
        if (path is null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Content-Disposition"] = "inline";
        return PhysicalFile(path, info.Value.ContentType ?? "application/octet-stream");
    }

    private async Task<(string FileName, string ContentType)?> StoreAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return null;
        if (file.Length > 8 * 1024 * 1024)
            throw new DomainException("Image too large.", "La imagen no puede pasar de 8 MB.");

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var (bytes, extension, contentType) = LookImageNormalizer.Normalize(buffer.ToArray());
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(RewardImageFiles.Directory(_env), name);
        await System.IO.File.WriteAllBytesAsync(path, bytes);
        return (name, contentType);
    }

    private bool Allow(string? key, string bucket, int limit)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume(bucket + "-ip", ip, limit, TimeSpan.FromMinutes(15)))
            return false;

        if (string.IsNullOrWhiteSpace(key))
            return true;

        return _quota.TryConsume(bucket + "-key", key.Trim(), limit, TimeSpan.FromMinutes(15));
    }

    public sealed class CodeRequest
    {
        public string? Phone { get; set; }
        public string? Code { get; set; }
    }

    public sealed class TokenRequest
    {
        public string? Token { get; set; }
    }

    public sealed class RedeemRequest
    {
        public string? Token { get; set; }
        public int OfferId { get; set; }
    }

    public sealed class OfferForm
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int PointCost { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public bool RemoveImage { get; set; }
        public IFormFile? Image { get; set; }
    }
}
