using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.Auth;
using Salon.Application.Scheduling;
using Salon.Domain.Common;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/salon-hours")]
[Authorize]
public class SalonHoursController : ControllerBase
{
    private readonly ISalonHours _hours;

    public SalonHoursController(ISalonHours hours) => _hours = hours;

    [HttpGet]
    [RequirePermission("horario.ver", "citas.ver", "agenda.ver")]
    public IActionResult Get() => Ok(_hours.GetWeek().Select(ToDto));

    [HttpPut]
    [RequirePermission("horario.editar")]
    public IActionResult Update([FromBody] List<SalonHoursDayRequest> days)
    {
        _hours.Save(days.Select(ToHours).ToList());
        return Ok(_hours.GetWeek().Select(ToDto));
    }

    private static SalonHoursDayResponse ToDto(SalonDayHours day) => new()
    {
        Day = day.Day.ToString(),
        Closed = day.Closed,
        Open = $"{(int)day.Open.TotalHours:00}:{day.Open.Minutes:00}",
        Close = $"{(int)day.Close.TotalHours:00}:{day.Close.Minutes:00}"
    };

    private static SalonDayHours ToHours(SalonHoursDayRequest day)
    {
        if (!Enum.TryParse<DayOfWeek>(day.Day, ignoreCase: true, out var weekday))
        {
            throw new DomainException(
                "Unknown weekday.",
                "Hay un día que no reconocemos. Usa lunes a domingo.");
        }

        return new SalonDayHours(weekday, day.Closed, Parse(day.Open), Parse(day.Close));
    }

    private static TimeSpan Parse(string? value)
    {
        if (TimeSpan.TryParse(value, out var time) && time >= TimeSpan.Zero && time < TimeSpan.FromHours(24))
            return new TimeSpan(time.Hours, time.Minutes, 0);

        throw new DomainException("Invalid opening hours.", "Usa horas con formato 09:00.");
    }
}

public class SalonHoursDayRequest
{
    public string Day { get; set; } = "";
    public bool Closed { get; set; }
    public string Open { get; set; } = "09:00";
    public string Close { get; set; } = "18:00";
}

public class SalonHoursDayResponse
{
    public string Day { get; set; } = "";
    public bool Closed { get; set; }
    public string Open { get; set; } = "";
    public string Close { get; set; } = "";
}
