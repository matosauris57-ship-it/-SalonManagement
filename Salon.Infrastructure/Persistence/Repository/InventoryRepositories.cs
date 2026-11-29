using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence.Repository;

public class ProductRepository : IProductRepository
{
    private readonly SalonDbContext _db;
    public ProductRepository(SalonDbContext db) => _db = db;

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
        => _db.Products.FirstOrDefaultAsync(p => p.Sku == sku.ToUpperInvariant(), cancellationToken);

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(cancellationToken);

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class StockMovementRepository : IStockMovementRepository
{
    private readonly SalonDbContext _db;
    public StockMovementRepository(SalonDbContext db) => _db = db;

    public async Task AddAsync(StockMovement movement, CancellationToken cancellationToken = default)
    {
        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockMovement>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default)
        => await _db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.OccurredAtUtc)
            .ToListAsync(cancellationToken);
}

public class ServiceCategoryRepository : IServiceCategoryRepository
{
    private readonly SalonDbContext _db;
    public ServiceCategoryRepository(SalonDbContext db) => _db = db;

    public async Task AddAsync(ServiceCategory category, CancellationToken cancellationToken = default)
    {
        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<ServiceCategory?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ServiceCategory>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.ServiceCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task UpdateAsync(ServiceCategory category, CancellationToken cancellationToken = default)
    {
        _db.ServiceCategories.Update(category);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class CashDrawerRepository : ICashDrawerRepository
{
    private readonly SalonDbContext _db;
    public CashDrawerRepository(SalonDbContext db) => _db = db;

    public async Task AddAsync(CashDrawerSession session, CancellationToken cancellationToken = default)
    {
        _db.CashDrawerSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<CashDrawerSession?> GetOpenSessionAsync(CancellationToken cancellationToken = default)
        => _db.CashDrawerSessions.FirstOrDefaultAsync(s => s.Status == "Open", cancellationToken);

    public Task<CashDrawerSession?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.CashDrawerSessions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task UpdateAsync(CashDrawerSession session, CancellationToken cancellationToken = default)
    {
        _db.CashDrawerSessions.Update(session);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CashDrawerSession>> GetRecentAsync(int take = 20, CancellationToken cancellationToken = default)
        => await _db.CashDrawerSessions.AsNoTracking()
            .OrderByDescending(s => s.OpenedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
}
