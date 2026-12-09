using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.UseCases.Plans;

namespace Salon.API.Controllers;

[ApiController]
[Authorize]
[Route("api/plans")]
public class PlansController : ControllerBase
{
    private readonly GetPlansHandler _list;
    private readonly CreatePlanHandler _create;
    private readonly UpdatePlanHandler _update;
    private readonly DeletePlanHandler _delete;

    public PlansController(
        GetPlansHandler list,
        CreatePlanHandler create,
        UpdatePlanHandler update,
        DeletePlanHandler delete)
    {
        _list = list;
        _create = create;
        _update = update;
        _delete = delete;
    }

    [HttpGet]
    [RequirePermission("planes.ver")]
    public async Task<IActionResult> List() => Ok(await _list.Handle());

    [HttpPost]
    [RequirePermission("planes.crear")]
    public async Task<IActionResult> Create([FromBody] SavePlanCommand command)
        => Created("", await _create.Handle(command));

    [HttpPut("{id:int}")]
    [RequirePermission("planes.editar")]
    public async Task<IActionResult> Update(int id, [FromBody] SavePlanCommand command)
        => Ok(await _update.Handle(id, command));

    [HttpDelete("{id:int}")]
    [RequirePermission("planes.eliminar")]
    public async Task<IActionResult> Delete(int id)
    {
        await _delete.Handle(id);
        return NoContent();
    }
}
