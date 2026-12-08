using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Retail / backbar inventory product.
/// </summary>
public class Product : AuditableEntity, IBelongsToBranch
{
    public int Id { get; private set; }
    public int BranchId { get; private set; }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }
    public string Name { get; private set; } = default!;
    public string Sku { get; private set; } = default!;
    public string? Brand { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int QuantityOnHand { get; private set; }
    public int ReorderLevel { get; private set; }
    public bool IsActive { get; private set; } = true;

    public string StockStatus =>
        QuantityOnHand <= 0 ? "OutOfStock" :
        QuantityOnHand <= ReorderLevel ? "Low" : "InStock";

    protected Product() { }

    public Product(string name, string sku, decimal unitPrice, int quantityOnHand, int reorderLevel = 5, string? brand = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Product name is required.");
        if (string.IsNullOrWhiteSpace(sku)) throw new DomainException("SKU is required.");
        if (unitPrice < 0) throw new DomainException("Unit price cannot be negative.");
        if (quantityOnHand < 0) throw new DomainException("Quantity cannot be negative.");
        if (reorderLevel < 0) throw new DomainException("Reorder level cannot be negative.");

        Name = name.Trim();
        Sku = sku.Trim().ToUpperInvariant();
        Brand = brand?.Trim();
        UnitPrice = unitPrice;
        QuantityOnHand = quantityOnHand;
        ReorderLevel = reorderLevel;
        IsActive = true;
    }

    public void Update(string name, string sku, decimal unitPrice, int reorderLevel, string? brand)
    {
        if (IsDeleted) throw new DomainException("Cannot update a deleted product.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Product name is required.");
        if (string.IsNullOrWhiteSpace(sku)) throw new DomainException("SKU is required.");
        if (unitPrice < 0) throw new DomainException("Unit price cannot be negative.");
        if (reorderLevel < 0) throw new DomainException("Reorder level cannot be negative.");

        Name = name.Trim();
        Sku = sku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        ReorderLevel = reorderLevel;
        Brand = brand?.Trim();
    }

    public void AdjustStock(int delta, string reason)
    {
        if (IsDeleted) throw new DomainException("Cannot adjust stock on a deleted product.");
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("Stock adjustment reason is required.");
        var next = QuantityOnHand + delta;
        if (next < 0) throw new DomainException("Insufficient stock.");
        QuantityOnHand = next;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
