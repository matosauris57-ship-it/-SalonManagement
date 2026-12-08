using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.UseCases.Reconciliation;

namespace Salon.API.Controllers;

[ApiController]
[Authorize]
[Route("api/reconciliation")]
public class ReconciliationController : ControllerBase
{
    private readonly GetDailyReconciliationHandler _day;
    private readonly CloseDayHandler _close;
    private readonly GetRecentReconciliationsHandler _recent;

    public ReconciliationController(
        GetDailyReconciliationHandler day,
        CloseDayHandler close,
        GetRecentReconciliationsHandler recent)
    {
        _day = day;
        _close = close;
        _recent = recent;
    }

    [HttpGet]
    [RequirePermission("ventas.ver")]
    public async Task<IActionResult> Get([FromQuery] DateTime? date)
    {
        var day = date?.Date ?? DateTime.UtcNow.Date;
        return Ok(await _day.Handle(day));
    }

    [HttpGet("history")]
    [RequirePermission("ventas.ver")]
    public async Task<IActionResult> History() => Ok(await _recent.Handle());

    [HttpPost("close")]
    [RequirePermission("ventas.estado")]
    public async Task<IActionResult> Close([FromBody] CloseDayCommand command)
        => Ok(await _close.Handle(command));
}
