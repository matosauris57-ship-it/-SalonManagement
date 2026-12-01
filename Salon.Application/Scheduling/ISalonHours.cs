namespace Salon.Application.Scheduling;

/// <summary>
/// Salon-wide opening hours. Used when a staff member has no schedule for that weekday.
/// </summary>
public interface ISalonHours
{
    SalonDayHours? Find(DayOfWeek day);

    IReadOnlyList<SalonDayHours> GetWeek();

    void Save(IReadOnlyList<SalonDayHours> week);
}
