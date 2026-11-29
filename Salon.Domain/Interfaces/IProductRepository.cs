using Salon.Domain.Entities;

namespace Salon.Domain.Interfaces;

public interface IProductRepository
{
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);
}

public interface IStockMovementRepository
{
    Task AddAsync(StockMovement movement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockMovement>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);
}

public interface IServiceCategoryRepository
{
    Task AddAsync(ServiceCategory category, CancellationToken cancellationToken = default);
    Task<ServiceCategory?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServiceCategory>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(ServiceCategory category, CancellationToken cancellationToken = default);
}

public interface ICashDrawerRepository
{
    Task AddAsync(CashDrawerSession session, CancellationToken cancellationToken = default);
    Task<CashDrawerSession?> GetOpenSessionAsync(CancellationToken cancellationToken = default);
    Task<CashDrawerSession?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task UpdateAsync(CashDrawerSession session, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashDrawerSession>> GetRecentAsync(int take = 20, CancellationToken cancellationToken = default);
}
