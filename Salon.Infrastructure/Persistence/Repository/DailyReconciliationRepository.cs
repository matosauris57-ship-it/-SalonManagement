using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence.Repository;

public class DailyReconciliationRepository : IDailyReconciliationRepository
{
    private readonly SalonDbContext _db;
    public DailyReconciliationRepository(SalonDbContext db) => _db = db;

    public Task<DailyReconciliation?> GetByDateAsync(DateTime businessDate, CancellationToken cancellationToken = default)
        => _db.DailyReconciliations.FirstOrDefaultAsync(d => d.BusinessDate == businessDate.Date, cancellationToken);

    public async Task AddAsync(DailyReconciliation reconciliation, CancellationToken cancellationToken = default)
    {
        _db.DailyReconciliations.Add(reconciliation);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DailyReconciliation>> GetRecentAsync(int take = 30, CancellationToken cancellationToken = default)
        => await _db.DailyReconciliations.AsNoTracking()
            .OrderByDescending(d => d.BusinessDate)
            .Take(take)
            .ToListAsync(cancellationToken);
}
