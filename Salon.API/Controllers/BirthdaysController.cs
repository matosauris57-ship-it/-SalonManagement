using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.UseCases.Birthdays;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/birthdays")]
[Authorize]
public class BirthdaysController : ControllerBase
{
    private readonly BirthdayMailService _birthdays;

    public BirthdaysController(BirthdayMailService birthdays) => _birthdays = birthdays;

    [HttpGet]
    [RequirePermission("clientes.ver")]
    public async Task<IActionResult> Upcoming()
        => Ok(await _birthdays.UpcomingAsync());

    [HttpPost("send")]
    [RequirePermission("clientes.editar")]
    public async Task<IActionResult> SendToday(CancellationToken cancellationToken)
        => Ok(await _birthdays.SendTodayAsync(cancellationToken));
}
