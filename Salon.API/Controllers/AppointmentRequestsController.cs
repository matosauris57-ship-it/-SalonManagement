using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Security;
using Salon.Application.Email;

namespace Salon.API.Controllers;

/// <summary>Solicitudes de hora del sitio público. Aún no crean una cita.</summary>
[ApiController]
[Route("api/appointments")]
public class AppointmentRequestsController : ControllerBase
{
    private readonly IBookingMailer _mailer;
    private readonly PublicActionQuota _quota;

    public AppointmentRequestsController(IBookingMailer mailer, PublicActionQuota quota)
    {
        _mailer = mailer;
        _quota = quota;
    }

    [HttpPost("request")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestVisit([FromBody] VisitRequest request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_quota.TryConsume("visit-ip", ip, 5, TimeSpan.FromHours(1)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiadas solicitudes. Espera un rato." });

        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length > 0 && !_quota.TryConsume("visit-email", email, 3, TimeSpan.FromHours(1)))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Demasiadas solicitudes. Espera un rato." });

        await _mailer.SendVisitRequestAsync(request);
        return Ok(new { sent = true });
    }
}
