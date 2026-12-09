using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Salon.API.Authorization;
using Salon.API.Looks;
using Salon.API.Security;
using Salon.Application.Messaging;
using Salon.Application.UseCases.Access;
using Salon.Application.UseCases.Looks;
using Salon.Domain.Common;
using Salon.Domain.Entities;

namespace Salon.API.Controllers;

/// <summary>
/// Publicaciones del sitio. La clienta envía una foto y queda pendiente hasta que el salón la aprueba.
/// </summary>
[ApiController]
[Route("api/looks")]
public class LooksController : ControllerBase
{
    private readonly SubmitLookPostHandler _submit;
    private readonly GetLookPostsHandler _list;
    private readonly GetPublicLooksHandler _publicList;
    private readonly ReviewLookPostHandler _review;
    private readonly GetLookPostFileHandler _file;
    private readonly IssueAccessCodeHandler _issueCode;
    private readonly VerifyAccessCodeHandler _verifyCode;
    private readonly PublicActionQuota _quota;
    private readonly IWebHostEnvironment _environment;

    public LooksController(
        SubmitLookPostHandler submit,
        GetLookPostsHandler list,
        GetPublicLooksHandler publicList,
        ReviewLookPostHandler review,
        GetLookPostFileHandler file,
        IssueAccessCodeHandler issueCode,
        VerifyAccessCodeHandler verifyCode,
        PublicActionQuota quota,
        IWebHostEnvironment environment)
    {
        _submit = submit;
        _list = list;
        _publicList = publicList;
        _review = review;
        _file = file;
        _issueCode = issueCode;
        _verifyCode = verifyCode;
        _quota = quota;
        _environment = environment;
    }

    [HttpPost("code")]
    [AllowAnonymous]
    public async Task<IActionResult> Code([FromBody] LoyaltyController.PhoneRequest request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume("code-ip", ip, 5, TimeSpan.FromMinutes(15)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        var digits = PhoneDigits.Normalize(request.Phone);
        if (PhoneDigits.IsPlausible(digits) && !_quota.TryConsume("code-phone", digits, 5, TimeSpan.FromMinutes(15)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        await _issueCode.IssueAsync(AccessCode.LookPurpose, request.Phone);
        return Ok(new { message = LoyaltyController.SentMessage });
    }

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicList() => Ok(await _publicList.Handle());

    [HttpGet("public/{id:int}/file")]
    [AllowAnonymous]
    public Task<IActionResult> PublicFile(int id) => FileOf(id, approvedOnly: true);

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("looks")]
    [RequestSizeLimit(Salon.API.Customers.CustomerPhotoFiles.MaxBytes + 1_000_000)]
    public async Task<IActionResult> Submit([FromForm] SubmitLookPostForm form)
    {
        if (!await _verifyCode.TryConsumeAsync(AccessCode.LookPurpose, form.Phone, form.Code))
            return BadRequest(new { error = LoyaltyController.InvalidCode });

        if (form.File is null || form.File.Length == 0)
            throw new DomainException("Image is required.", "Adjunta una imagen.");
        if (form.File.Length > Salon.API.Customers.CustomerPhotoFiles.MaxBytes)
            throw new DomainException("Image is too large.", "La imagen no puede superar 8 MB.");

        await using var buffer = new MemoryStream();
        await form.File.CopyToAsync(buffer);
        var normalized = LookImageNormalizer.Normalize(buffer.ToArray());

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume("look-day", ip, 20, TimeSpan.FromDays(1)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Has llegado al límite de publicaciones de hoy." });

        var storedName = $"{Guid.NewGuid():N}{normalized.Extension}";
        var directory = LookPostFiles.DirectoryFor(_environment.ContentRootPath);
        Directory.CreateDirectory(directory);
        var fullPath = LookPostFiles.PathFor(_environment.ContentRootPath, storedName);
        await System.IO.File.WriteAllBytesAsync(fullPath, normalized.Bytes);

        try
        {
            var post = await _submit.Handle(new SubmitLookPostCommand
            {
                AuthorName = form.AuthorName,
                Caption = form.Caption,
                StoredFileName = storedName,
                ContentType = normalized.ContentType
            });
            return Ok(post);
        }
        catch
        {
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
            throw;
        }
    }

    [HttpGet]
    [Authorize]
    [RequirePermission("publicaciones.ver")]
    public async Task<IActionResult> List([FromQuery] string? status) => Ok(await _list.Handle(status));

    [HttpGet("{id:int}/file")]
    [Authorize]
    [RequirePermission("publicaciones.ver")]
    public Task<IActionResult> StaffFile(int id) => FileOf(id, approvedOnly: false);

    [HttpPost("{id:int}/approve")]
    [Authorize]
    [RequirePermission("publicaciones.estado")]
    public async Task<IActionResult> Approve(int id) => Ok(await _review.Approve(id));

    [HttpPost("{id:int}/reject")]
    [Authorize]
    [RequirePermission("publicaciones.estado")]
    public async Task<IActionResult> Reject(int id)
    {
        var existing = await _file.Handle(id, approvedOnly: false);
        var dto = await _review.Reject(id);
        var path = LookPostFiles.PathFor(_environment.ContentRootPath, existing.StoredFileName);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);
        return Ok(dto);
    }

    private async Task<IActionResult> FileOf(int id, bool approvedOnly)
    {
        var post = await _file.Handle(id, approvedOnly);
        var path = LookPostFiles.PathFor(_environment.ContentRootPath, post.StoredFileName);
        if (!System.IO.File.Exists(path))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = post.Status == LookPost.ApprovedStatus
            ? "public, max-age=86400"
            : "no-store";
        Response.Headers["Content-Disposition"] = "inline";
        return PhysicalFile(path, post.ContentType);
    }
}
