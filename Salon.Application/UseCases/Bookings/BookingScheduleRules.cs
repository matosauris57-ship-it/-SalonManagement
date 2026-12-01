using Salon.Application.Scheduling;
using Salon.Domain.Entities;

namespace Salon.Application.UseCases.Bookings;

/// <summary>
/// Decides whether a booking fits the staff shift or, if there is no shift, the salon hours.
/// Returns a message for the screen, or null when the time is allowed. It does not throw:
/// a throw inside the database transaction stops the debugger.
/// </summary>
internal static class BookingScheduleRules
{
    public static string? Rejection(
        StaffSchedule? schedule,
        ISalonHours? salonHours,
        DayOfWeek day,
        TimeSpan start,
        TimeSpan end)
    {
        if (schedule is not null)
        {
            if (!schedule.CoversWindow(start, end))
            {
                return $"Esa hora queda fuera del horario de este profesional ({Fmt(schedule.StartTime)}–{Fmt(schedule.EndTime)}). Elige una hora dentro de su jornada.";
            }

            return null;
        }

        var salonDay = salonHours?.Find(day);
        if (salonDay is { Closed: false })
        {
            if (start >= salonDay.Open && end <= salonDay.Close)
                return null;

            return $"Esa hora queda fuera del horario del salón ({Fmt(salonDay.Open)}–{Fmt(salonDay.Close)}). Elige una hora entre la apertura y el cierre.";
        }

        var dayName = SpanishDay(day);
        return salonDay is { Closed: true }
            ? $"No se puede reservar un {dayName}: el salón está cerrado. Si ese día debe abrir, cámbialo en Horario del salón."
            : $"Este profesional no tiene horario el {dayName}. Configura su jornada en Personal o abre ese día en Horario del salón.";
    }

    private static string Fmt(TimeSpan time) => $"{(int)time.TotalHours:00}:{time.Minutes:00}";

    private static string SpanishDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "lunes",
        DayOfWeek.Tuesday => "martes",
        DayOfWeek.Wednesday => "miércoles",
        DayOfWeek.Thursday => "jueves",
        DayOfWeek.Friday => "viernes",
        DayOfWeek.Saturday => "sábado",
        _ => "domingo"
    };
}
