using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence.Repository;

public class BranchRepository : IBranchRepository
{
    private readonly SalonDbContext _db;
    public BranchRepository(SalonDbContext db) => _db = db;

    public async Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(cancellationToken);

    public Task<Branch?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Branches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task AddAsync(Branch branch, CancellationToken cancellationToken = default)
    {
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Branch branch, CancellationToken cancellationToken = default)
    {
        _db.Branches.Update(branch);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
