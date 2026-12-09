using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence.Repository;

public class PromotionRepository : IPromotionRepository
{
    private readonly SalonDbContext _context;

    public PromotionRepository(SalonDbContext context) => _context = context;

    public async Task AddAsync(Promotion promotion)
    {
        _context.Promotions.Add(promotion);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Promotion promotion)
    {
        _context.Promotions.Update(promotion);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Promotion promotion)
    {
        _context.Promotions.Remove(promotion);
        await _context.SaveChangesAsync();
    }

    public Task<Promotion?> GetAsync(int id)
        => _context.Promotions.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Promotion>> ListAsync()
        => await _context.Promotions
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Promotion>> ListPublicAsync(DateTime today)
    {
        var day = today.Date;
        return await _context.Promotions
            .AsNoTracking()
            .Where(p => p.IsActive
                && (p.StartsOn == null || p.StartsOn <= day)
                && (p.EndsOn == null || p.EndsOn >= day))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }
}
