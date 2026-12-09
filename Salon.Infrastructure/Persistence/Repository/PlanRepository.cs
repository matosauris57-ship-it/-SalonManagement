using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class PlanRepository : IPlanRepository
{
    private readonly SalonDbContext _context;

    public PlanRepository(SalonDbContext context) => _context = context;

    public async Task<IReadOnlyList<Plan>> GetAllAsync()
        => await _context.Plans
            .AsNoTracking()
            .Include(p => p.Services)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<Plan?> GetByIdAsync(int id)
        => await _context.Plans
            .Include(p => p.Services)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task AddAsync(Plan plan)
    {
        _context.Plans.Add(plan);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync() => _context.SaveChangesAsync();

    public async Task DeleteAsync(Plan plan)
    {
        _context.Plans.Remove(plan);
        await _context.SaveChangesAsync();
    }
}
