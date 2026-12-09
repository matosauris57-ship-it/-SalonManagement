using Salon.Application.Email;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Birthdays;

public sealed record BirthdayListItem(
    int Id,
    string Name,
    string? Email,
    string Date,
    bool Today,
    bool Mailed);

public sealed record BirthdayDispatch(int Due, int Sent, bool Ready);

public sealed class BirthdayMailService
{
    private readonly ICustomerRepository _customers;
    private readonly IBookingMailer _mailer;

    public BirthdayMailService(ICustomerRepository customers, IBookingMailer mailer)
    {
        _customers = customers;
        _mailer = mailer;
    }

    public async Task<IReadOnlyList<BirthdayListItem>> UpcomingAsync()
    {
        var today = DateTime.Today;
        var people = await _customers.ListBirthdaysAsync();
        return people
            .Select(person => new { person, next = NextBirthday(person.DateOfBirth, today) })
            .Where(item => (item.next - today).TotalDays <= 14)
            .OrderBy(item => item.next)
            .ThenBy(item => item.person.LastName)
            .Select(item => new BirthdayListItem(
                item.person.Id,
                $"{item.person.FirstName} {item.person.LastName}".Trim(),
                item.person.Email,
                item.next.ToString("yyyy-MM-dd"),
                item.next == today,
                item.person.BirthdayMailYear == today.Year && item.next == today))
            .ToList();
    }

    public async Task<BirthdayDispatch> SendTodayAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        if (!_mailer.Ready(EmailPurpose.Birthday))
            return new BirthdayDispatch(0, 0, false);

        var due = await _customers.ListDueBirthdaysAsync(today);
        var sent = new List<int>();
        foreach (var person in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await _mailer.TrySendCustomerAsync(
                    EmailPurpose.Birthday, person.FirstName, person.Email, null, cancellationToken))
                sent.Add(person.Id);
        }

        await _customers.MarkBirthdayMailAsync(sent, today.Year);
        return new BirthdayDispatch(due.Count, sent.Count, true);
    }

    private static DateTime NextBirthday(DateTime dateOfBirth, DateTime today)
    {
        var year = today.Year;
        var candidate = OnYear(dateOfBirth, year);
        if (candidate < today.Date)
            candidate = OnYear(dateOfBirth, year + 1);
        return candidate;
    }

    private static DateTime OnYear(DateTime dateOfBirth, int year)
    {
        var day = dateOfBirth.Day;
        if (dateOfBirth.Month == 2 && day == 29 && !DateTime.IsLeapYear(year))
            day = 28;
        return new DateTime(year, dateOfBirth.Month, day);
    }
}
