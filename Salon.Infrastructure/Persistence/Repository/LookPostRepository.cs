using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Repositories;

public class LookPostRepository : ILookPostRepository
{
    private readonly SalonDbContext _context;

    public LookPostRepository(SalonDbContext context) => _context = context;

    public async Task AddAsync(LookPost post)
    {
        _context.LookPosts.Add(post);
        await _context.SaveChangesAsync();
    }

    public Task<LookPost?> GetByIdAsync(int id) =>
        _context.LookPosts.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<LookPost>> ListAsync(string? status)
    {
        var query = _context.LookPosts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status);

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public Task SaveAsync() => _context.SaveChangesAsync();
}
