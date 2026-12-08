using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Saved end-of-day close. Rows are never updated or deleted.
/// </summary>
public class DailyReconciliation : IBelongsToBranch
{
    public int Id { get; private set; }
    public int BranchId { get; private set; }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }
    public DateTime BusinessDate { get; private set; }
    public decimal GrossRevenue { get; private set; }
    public decimal TotalRefunded { get; private set; }
    public decimal TotalVoided { get; private set; }
    public decimal NetRevenue { get; private set; }
    public decimal CashNet { get; private set; }
    public decimal CardNet { get; private set; }
    public decimal EftNet { get; private set; }
    public decimal VoucherNet { get; private set; }
    public decimal OpeningFloat { get; private set; }
    public decimal ExpectedCash { get; private set; }
    public decimal CountedCash { get; private set; }
    public decimal Variance { get; private set; }
    public int ClosedByUserId { get; private set; }
    public string ClosedByEmail { get; private set; } = "";
    public DateTime ClosedAtUtc { get; private set; }
    public string? Notes { get; private set; }

    protected DailyReconciliation() { }

    public DailyReconciliation(
        DateTime businessDate,
        decimal grossRevenue,
        decimal totalRefunded,
        decimal totalVoided,
        decimal cashNet,
        decimal cardNet,
        decimal eftNet,
        decimal voucherNet,
        decimal openingFloat,
        decimal countedCash,
        int closedByUserId,
        string closedByEmail,
        string? notes)
    {
        if (openingFloat < 0)
            throw new DomainException("Opening float cannot be negative.", "El fondo de caja no puede ser negativo.");
        if (countedCash < 0)
            throw new DomainException("Counted cash cannot be negative.", "El efectivo contado no puede ser negativo.");
        if (closedByUserId <= 0)
            throw new DomainException("User is required.", "Hay que iniciar sesión para cerrar el día.");
        if (string.IsNullOrWhiteSpace(closedByEmail))
            throw new DomainException("Email is required.", "Hay que iniciar sesión para cerrar el día.");
        if (notes?.Length > 500)
            throw new DomainException("Notes cannot exceed 500 characters.");

        BusinessDate = businessDate.Date;
        GrossRevenue = grossRevenue;
        TotalRefunded = totalRefunded;
        TotalVoided = totalVoided;
        NetRevenue = grossRevenue - totalRefunded;
        CashNet = cashNet;
        CardNet = cardNet;
        EftNet = eftNet;
        VoucherNet = voucherNet;
        OpeningFloat = openingFloat;
        ExpectedCash = openingFloat + cashNet;
        CountedCash = countedCash;
        Variance = countedCash - ExpectedCash;
        ClosedByUserId = closedByUserId;
        ClosedByEmail = closedByEmail.Trim();
        ClosedAtUtc = DateTime.UtcNow;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
