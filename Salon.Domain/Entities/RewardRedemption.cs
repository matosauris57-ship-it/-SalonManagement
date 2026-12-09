using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// A point spend waiting at reception. Points leave the balance when this is created.
/// Cancelling a pending row puts them back. Delivering does not change the balance.
/// </summary>
public class RewardRedemption
{
    public const string Pending = "Pending";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public int OfferId { get; private set; }
    public string OfferName { get; private set; } = string.Empty;
    public int PointCost { get; private set; }
    public int PercentCost { get; private set; }
    public string Status { get; private set; } = Pending;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    protected RewardRedemption() { }

    public RewardRedemption(int customerId, RewardOffer offer)
    {
        CustomerId = customerId;
        OfferId = offer.Id;
        OfferName = offer.Name;
        PointCost = offer.PointCost;
        PercentCost = offer.PointCost * 100;
        Status = Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void Deliver()
    {
        if (Status != Pending)
            throw new DomainException("Not pending.", "Ese canje ya no está pendiente.");

        Status = Delivered;
        ClosedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status != Pending)
            throw new DomainException("Not pending.", "Ese canje ya no está pendiente.");

        Status = Cancelled;
        ClosedAt = DateTime.UtcNow;
    }
}
