using Salon.Application.Common.Interfaces;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Inventory;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public string? Brand { get; set; }
    public decimal UnitPrice { get; set; }
    public int QuantityOnHand { get; set; }
    public int ReorderLevel { get; set; }
    public string StockStatus { get; set; } = default!;
    public bool IsActive { get; set; }
}

public class CreateProductCommand
{
    public string Name { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public string? Brand { get; set; }
    public decimal UnitPrice { get; set; }
    public int QuantityOnHand { get; set; }
    public int ReorderLevel { get; set; } = 5;
}

public class AdjustStockCommand
{
    public int ProductId { get; set; }
    public int QuantityDelta { get; set; }
    public string Reason { get; set; } = default!;
    public StockMovementType Type { get; set; } = StockMovementType.Adjustment;
}

public class CreateProductHandler
{
    private readonly IProductRepository _products;
    private readonly IStockMovementRepository _movements;
    private readonly ICurrentUserService _currentUser;

    public CreateProductHandler(IProductRepository products, IStockMovementRepository movements, ICurrentUserService currentUser)
    {
        _products = products;
        _movements = movements;
        _currentUser = currentUser;
    }

    public async Task<ProductDto> Handle(CreateProductCommand command)
    {
        var existing = await _products.GetBySkuAsync(command.Sku);
        if (existing is not null)
            throw new DomainException($"SKU '{command.Sku}' already exists.");

        var product = new Product(command.Name, command.Sku, command.UnitPrice, command.QuantityOnHand, command.ReorderLevel, command.Brand);
        await _products.AddAsync(product);

        if (command.QuantityOnHand != 0)
        {
            await _movements.AddAsync(new StockMovement(
                product.Id, StockMovementType.Purchase, command.QuantityOnHand,
                "Initial stock", _currentUser.UserEmail));
        }

        return Map(product);
    }

    internal static ProductDto Map(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Sku = p.Sku,
        Brand = p.Brand,
        UnitPrice = p.UnitPrice,
        QuantityOnHand = p.QuantityOnHand,
        ReorderLevel = p.ReorderLevel,
        StockStatus = p.StockStatus,
        IsActive = p.IsActive
    };
}

public class GetProductsHandler
{
    private readonly IProductRepository _products;
    public GetProductsHandler(IProductRepository products) => _products = products;

    public async Task<IReadOnlyList<ProductDto>> Handle()
        => (await _products.GetAllAsync()).Select(CreateProductHandler.Map).ToList();
}

public class AdjustStockHandler
{
    private readonly IProductRepository _products;
    private readonly IStockMovementRepository _movements;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AdjustStockHandler(
        IProductRepository products,
        IStockMovementRepository movements,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork)
    {
        _products = products;
        _movements = movements;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProductDto> Handle(AdjustStockCommand command)
    {
        Product? updated = null;
        await _unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            var product = await _products.GetByIdAsync(command.ProductId)
                ?? throw new NotFoundException("Product", command.ProductId);

            product.AdjustStock(command.QuantityDelta, command.Reason);
            await _products.UpdateAsync(product);
            await _movements.AddAsync(new StockMovement(
                product.Id, command.Type, command.QuantityDelta, command.Reason, _currentUser.UserEmail));
            updated = product;
        });

        return CreateProductHandler.Map(updated!);
    }
}
