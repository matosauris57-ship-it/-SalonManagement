using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Enums;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of ICustomerRepository.
///
/// Notable additions over your original:
/// - GetByIdAsync uses IgnoreQueryFilters() so deleted records are still loadable by ID.
/// - SearchAsync does a fast SQL LIKE query across name and phone — no in-memory filtering.
/// - GetPagedAsync pushes Skip/Take to SQL so large customer lists stay performant.
/// </summary>
public class CustomerRepository : ICustomerRepository
{
    private readonly SalonDbContext _context;

    public CustomerRepository(SalonDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task AddAsync(Customer customer)
    {
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();
    }

    /// <inheritdoc />
    /// <remarks>
    /// IgnoreQueryFilters() allows loading soft-deleted records by ID.
    /// Tracking ON so Update/SoftDelete changes are tracked correctly.
    /// </remarks>
    public async Task<Customer?> GetByIdAsync(int id)
        => await _context.Customers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.Id == id);

    /// <inheritdoc />
    /// <remarks>
    /// Ordered alphabetically by LastName then FirstName.
    /// Soft-deleted excluded by global query filter.
    /// </remarks>
    public async Task<IEnumerable<Customer>> GetPagedAsync(int skip, int take)
        => await _context.Customers
            .AsNoTracking()
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

    /// <inheritdoc />
    /// <remarks>
    /// Searches across FirstName, LastName, combined FirstName+LastName, and Phone.
    /// EF Core translates Contains() to SQL LIKE '%term%'.
    /// Capped at 20 results to keep the reception picker fast.
    /// Soft-deleted excluded by global query filter.
    /// </remarks>
    public async Task<IEnumerable<Customer>> SearchAsync(string searchTerm)
    {
        var term = searchTerm.ToLower().Trim();

        return await _context.Customers
            .AsNoTracking()
            .Where(c =>
                c.FirstName.ToLower().Contains(term) ||
                c.LastName.ToLower().Contains(term) ||
                (c.FirstName.ToLower() + " " + c.LastName.ToLower()).Contains(term) ||
                c.Phone.Contains(term))
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Take(20)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<Customer?> GetByEmailAsync(string email)
        => await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Email == email.ToLowerInvariant());

    /// <inheritdoc />
    public async Task<Customer?> GetByPhoneAsync(string phone)
        => await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Phone == phone.Trim());

    public async Task<Customer?> FindByPhoneDigitsAsync(string digits)
    {
        if (digits.Length < 8)
            return null;

        var exact = await _context.Customers.FirstOrDefaultAsync(c =>
            c.Phone.Replace(" ", "").Replace("-", "").Replace(".", "").Replace("+", "") == digits);
        if (exact is not null || digits.Length < 9)
            return exact;

        return await _context.Customers.FirstOrDefaultAsync(c =>
            c.Phone.Replace(" ", "").Replace("-", "").Replace(".", "").Replace("+", "").EndsWith(digits));
    }

    public async Task<int> SumLoyaltyPercentAsync(int customerId)
        => await (
            from booking in _context.Bookings.IgnoreQueryFilters()
            join service in _context.Services.IgnoreQueryFilters() on booking.ServiceId equals service.Id
            where booking.CustomerId == customerId
                  && !booking.IsDeleted
                  && booking.Status == BookingStatus.Completed
            select (int?)(booking.LoyaltyStarPercent ?? service.StarPercent)
        ).SumAsync(value => value ?? 0);

    /// <inheritdoc />
    public async Task UpdateAsync(Customer customer)
    {
        _context.Customers.Update(customer);
        await _context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Customer customer)
    {
        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Customer>> GetAllAsync()
        => await _context.Customers
            .AsNoTracking()
            .ToListAsync();

    public async Task<IReadOnlyList<MailRecipient>> ListEmailRecipientsAsync()
        => await _context.Customers
            .AsNoTracking()
            .Where(c => c.Email != null && c.Email != "")
            .Select(c => new MailRecipient(c.Id, c.FirstName, c.Email!))
            .ToListAsync();

    public async Task<IReadOnlyList<MailRecipient>> ListDueBirthdaysAsync(DateTime today)
    {
        var days = new List<int> { today.Day };
        if (today.Month == 2 && today.Day == 28 && !DateTime.IsLeapYear(today.Year))
            days.Add(29);

        return await _context.Customers
            .AsNoTracking()
            .Where(c => c.Email != null && c.Email != ""
                && c.DateOfBirth != null
                && c.DateOfBirth.Value.Month == today.Month
                && days.Contains(c.DateOfBirth.Value.Day)
                && (c.BirthdayMailYear == null || c.BirthdayMailYear < today.Year))
            .Select(c => new MailRecipient(c.Id, c.FirstName, c.Email!))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<BirthdayPerson>> ListBirthdaysAsync()
        => await _context.Customers
            .AsNoTracking()
            .Where(c => c.DateOfBirth != null)
            .OrderBy(c => c.LastName)
            .Select(c => new BirthdayPerson(
                c.Id, c.FirstName, c.LastName, c.Email, c.DateOfBirth!.Value, c.BirthdayMailYear))
            .ToListAsync();

    public async Task MarkBirthdayMailAsync(IReadOnlyCollection<int> customerIds, int year)
    {
        if (customerIds.Count == 0)
            return;

        await _context.Customers
            .Where(c => customerIds.Contains(c.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.BirthdayMailYear, year));
    }
}