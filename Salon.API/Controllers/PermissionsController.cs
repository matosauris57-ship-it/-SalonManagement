using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.Auth;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/permissions")]
[Authorize]
public class PermissionsController : ControllerBase
{
    private readonly IRolePermissionStore _store;

    public PermissionsController(IRolePermissionStore store) => _store = store;

    public sealed class SavePermissionsRequest
    {
        public List<string> Permissions { get; set; } = [];
    }

    [HttpGet("me")]
    public IActionResult Mine()
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
        return Ok(new { role, permissions = _store.Get(role) });
    }

    [HttpGet]
    [RequirePermission("cuentas.ver")]
    public IActionResult Matrix()
    {
        var roles = new[]
        {
            Row(Roles.Owner, "Dueño", locked: true),
            Row(Roles.Reception, "Recepción", locked: false),
            Row(Roles.Staff, "Estilista", locked: false),
        };

        return Ok(new
        {
            modules = PermissionCatalog.Modules.Select(m => new
            {
                key = m.Key,
                label = m.Label,
                hint = m.Hint,
                actions = m.Actions.Select(a => new { key = a.Key, label = a.Label, code = PermissionCatalog.Code(m.Key, a.Key) })
            }),
            roles
        });
    }

    [HttpPut("{role}")]
    [RequirePermission("cuentas.editar")]
    public IActionResult Save(string role, [FromBody] SavePermissionsRequest body)
    {
        _store.Save(role, body.Permissions ?? []);
        return Ok(new { role, permissions = _store.Get(role) });
    }

    [HttpPost("{role}/reset")]
    [RequirePermission("cuentas.editar")]
    public IActionResult Reset(string role)
    {
        _store.Reset(role);
        return Ok(new { role, permissions = _store.Get(role) });
    }

    private object Row(string key, string label, bool locked) => new
    {
        key,
        label,
        locked,
        permissions = _store.Get(key)
    };
}
