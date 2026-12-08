using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.UseCases.Branches;
using Salon.Domain.Interfaces;

namespace Salon.API.Controllers;

[ApiController]
[Authorize]
[Route("api/branches")]
public class BranchesController : ControllerBase
{
    private readonly GetBranchesHandler _list;
    private readonly CreateBranchHandler _create;
    private readonly UpdateBranchHandler _update;
    private readonly SetBranchActiveHandler _active;
    private readonly ICurrentBranch _current;

    public BranchesController(
        GetBranchesHandler list,
        CreateBranchHandler create,
        UpdateBranchHandler update,
        SetBranchActiveHandler active,
        ICurrentBranch current)
    {
        _list = list;
        _create = create;
        _update = update;
        _active = active;
        _current = current;
    }

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await _list.Handle());

    [HttpGet("current")]
    public IActionResult Current() => Ok(new { branchId = _current.BranchId });

    [HttpPost]
    [RequirePermission("sucursales.editar")]
    public async Task<IActionResult> Create([FromBody] SaveBranchCommand command)
        => Created("", await _create.Handle(command));

    [HttpPut("{id:int}")]
    [RequirePermission("sucursales.editar")]
    public async Task<IActionResult> Update(int id, [FromBody] SaveBranchCommand command)
        => Ok(await _update.Handle(id, command));

    [HttpPatch("{id:int}/active")]
    [RequirePermission("sucursales.editar")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveRequest request)
        => Ok(await _active.Handle(id, request.Active));

    public class SetActiveRequest
    {
        public bool Active { get; set; }
    }
}
