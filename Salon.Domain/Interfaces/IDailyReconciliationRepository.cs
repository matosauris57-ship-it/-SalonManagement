using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IDailyReconciliationRepository
{
    Task<DailyReconciliation?> GetByDateAsync(DateTime businessDate, CancellationToken cancellationToken = default);
    Task AddAsync(DailyReconciliation reconciliation, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyReconciliation>> GetRecentAsync(int take = 30, CancellationToken cancellationToken = default);
}
