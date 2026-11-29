using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public enum StockMovementType
{
    Purchase = 1,
    Sale = 2,
    Adjustment = 3,
    Waste = 4
}

/// <summary>
/// Immutable inventory ledger entry.
/// </summary>
public class StockMovement
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public StockMovementType Type { get; private set; }
    public int QuantityDelta { get; private set; }
    public string Reason { get; private set; } = default!;
    public DateTime OccurredAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = default!;

    protected StockMovement() { }

    public StockMovement(int productId, StockMovementType type, int quantityDelta, string reason, string recordedBy)
    {
        if (productId <= 0) throw new DomainException("Product id is required.");
        if (quantityDelta == 0) throw new DomainException("Quantity delta cannot be zero.");
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("Reason is required.");

        ProductId = productId;
        Type = type;
        QuantityDelta = quantityDelta;
        Reason = reason.Trim();
        RecordedBy = string.IsNullOrWhiteSpace(recordedBy) ? "system" : recordedBy;
        OccurredAtUtc = DateTime.UtcNow;
    }
}
