using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class AccessCodeRepository : IAccessCodeRepository
{
    private readonly SalonDbContext _context;

    public AccessCodeRepository(SalonDbContext context) => _context = context;

    public async Task AddAsync(AccessCode code)
    {
        _context.AccessCodes.Add(code);
        await _context.SaveChangesAsync();
    }

    public Task<AccessCode?> LatestOpenAsync(string purpose, string phoneDigits)
        => _context.AccessCodes
            .Where(c => c.Purpose == purpose && c.PhoneDigits == phoneDigits && c.ConsumedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

    public async Task InvalidateOpenAsync(string purpose, string phoneDigits)
    {
        var open = await _context.AccessCodes
            .Where(c => c.Purpose == purpose && c.PhoneDigits == phoneDigits && c.ConsumedAt == null)
            .ToListAsync();
        foreach (var code in open)
            code.Invalidate();
        if (open.Count > 0)
            await _context.SaveChangesAsync();
    }

    public Task SaveAsync() => _context.SaveChangesAsync();
}
