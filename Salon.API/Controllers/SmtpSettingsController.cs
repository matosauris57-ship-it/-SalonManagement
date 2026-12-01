using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.Email;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/smtp")]
[Authorize]
public class SmtpSettingsController : ControllerBase
{
    private readonly IEmailTemplateStore _store;
    private readonly IBookingMailer _mailer;

    public SmtpSettingsController(IEmailTemplateStore store, IBookingMailer mailer)
    {
        _store = store;
        _mailer = mailer;
    }

    [HttpGet]
    [RequirePermission("correos.ver")]
    public IActionResult Get() => Ok(_store.Get().Smtp);

    [HttpPut]
    [RequirePermission("correos.editar")]
    public IActionResult Save([FromBody] SmtpSettingsDraft draft)
    {
        _store.SaveSmtp(draft);
        return Ok(_store.Get().Smtp);
    }

    [HttpPost("test")]
    [RequirePermission("correos.editar")]
    public async Task<IActionResult> Test([FromBody] SmtpTestRequest request)
    {
        await _mailer.SendTestAsync(request.To ?? "");
        return Ok(new { sent = true });
    }
}

public sealed class SmtpTestRequest
{
    public string? To { get; set; }
}
