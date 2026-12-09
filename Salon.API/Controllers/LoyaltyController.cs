using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.API.Security;
using Salon.Application.Messaging;
using Salon.Application.UseCases.Access;
using Salon.Application.UseCases.Loyalty;
using Salon.Application.UseCases.Rewards;
using Salon.Domain.Entities;

namespace Salon.API.Controllers;

/// <summary>
/// Public card lookup uses a WhatsApp code. The gift is redeemed only by staff.
/// </summary>
[ApiController]
[Route("api/loyalty")]
public class LoyaltyController : ControllerBase
{
    public const string SentMessage = "Si el teléfono está en el salón, te enviamos un código por WhatsApp.";
    public const string InvalidCode = "El código no es válido o caducó.";

    private readonly IssueAccessCodeHandler _issue;
    private readonly VerifyAccessCodeHandler _verify;
    private readonly ReadLoyaltyCardHandler _read;
    private readonly RedeemLoyaltyGiftHandler _redeem;
    private readonly RewardService _shop;
    private readonly PublicActionQuota _quota;

    public LoyaltyController(
        IssueAccessCodeHandler issue,
        VerifyAccessCodeHandler verify,
        ReadLoyaltyCardHandler read,
        RedeemLoyaltyGiftHandler redeem,
        RewardService shop,
        PublicActionQuota quota)
    {
        _issue = issue;
        _verify = verify;
        _read = read;
        _redeem = redeem;
        _shop = shop;
        _quota = quota;
    }

    [HttpPost("code")]
    [AllowAnonymous]
    public async Task<IActionResult> Code([FromBody] PhoneRequest request)
    {
        if (!AllowCode(request.Phone))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        await _issue.IssueAsync(AccessCode.LoyaltyPurpose, request.Phone);
        return Ok(new { message = SentMessage });
    }

    [HttpPost("card")]
    [AllowAnonymous]
    public async Task<IActionResult> Card([FromBody] CodeRequest request)
    {
        if (!AllowCode(request.Phone))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiados intentos. Espera unos minutos." });

        var ok = await _verify.TryConsumeAsync(AccessCode.LoyaltyPurpose, request.Phone, request.Code);
        if (!ok)
            return BadRequest(new { error = InvalidCode });

        var card = await _read.ReadAsync(request.Phone);
        if (card is null)
            return BadRequest(new { error = InvalidCode });

        var session = await _shop.OpenAsync(request.Phone);
        return Ok(new
        {
            card.Name,
            card.Points,
            card.Goal,
            card.GiftReady,
            card.LastVisit,
            stars = session?.Stars ?? 0,
            shopToken = session?.Token
        });
    }

    [HttpPost("{customerId:int}/redeem")]
    [Authorize]
    [RequirePermission("fidelidad.canjear")]
    public async Task<IActionResult> Redeem(int customerId)
    {
        var view = await _redeem.RedeemAsync(customerId);
        return Ok(new { points = view.Points, giftReady = view.GiftReady, goal = LoyaltyBalance.Goal });
    }

    private bool AllowCode(string? phone)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume("code-ip", ip, 5, TimeSpan.FromMinutes(15)))
            return false;

        var digits = PhoneDigits.Normalize(phone);
        if (!PhoneDigits.IsPlausible(digits))
            return true;

        return _quota.TryConsume("code-phone", digits, 5, TimeSpan.FromMinutes(15));
    }

    public sealed class PhoneRequest
    {
        public string? Phone { get; set; }
    }

    public sealed class CodeRequest
    {
        public string? Phone { get; set; }
        public string? Code { get; set; }
    }
}
