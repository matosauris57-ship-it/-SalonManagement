using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.Email;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/email-templates")]
[Authorize]
public class EmailTemplatesController : ControllerBase
{
    private readonly IEmailTemplateStore _store;

    public EmailTemplatesController(IEmailTemplateStore store) => _store = store;

    [HttpGet]
    [RequirePermission("correos.ver")]
    public IActionResult Get() => Ok(_store.Get());

    [HttpPost]
    [RequirePermission("correos.editar")]
    public IActionResult Create([FromBody] EmailTemplateDraft draft) => Ok(_store.Add(draft));

    [HttpPut("smtp")]
    [RequirePermission("correos.editar")]
    public IActionResult SaveSmtp([FromBody] SmtpSettingsDraft draft)
    {
        _store.SaveSmtp(draft);
        return Ok(_store.Get().Smtp);
    }

    [HttpPut("{id}")]
    [RequirePermission("correos.editar")]
    public IActionResult Update(string id, [FromBody] EmailTemplateDraft draft) => Ok(_store.Update(id, draft));

    [HttpDelete("{id}")]
    [RequirePermission("correos.editar")]
    public IActionResult Delete(string id)
    {
        _store.Delete(id);
        return NoContent();
    }
}
