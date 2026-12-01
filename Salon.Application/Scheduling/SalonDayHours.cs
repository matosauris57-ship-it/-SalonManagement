namespace Salon.Application.Scheduling;

/// <summary>
/// Opening hours for one weekday. Closed days reject bookings that have no staff schedule.
/// </summary>
public sealed record SalonDayHours(DayOfWeek Day, bool Closed, TimeSpan Open, TimeSpan Close);
