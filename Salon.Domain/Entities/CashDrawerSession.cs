using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Represents an open cash drawer / till session for end-of-day accountability.
/// </summary>
public class CashDrawerSession : IBelongsToBranch
{
    public int Id { get; private set; }
    public int BranchId { get; private set; }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }
    public int OpenedByStaffId { get; private set; }
    public int? ClosedByStaffId { get; private set; }
    public decimal OpeningFloat { get; private set; }
    public decimal? ClosingAmount { get; private set; }
    public decimal? ExpectedCash { get; private set; }
    public DateTime OpenedAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public string Status { get; private set; } = "Open";
    public string? Notes { get; private set; }

    public bool IsOpen => Status == "Open";

    protected CashDrawerSession() { }

    public CashDrawerSession(int openedByStaffId, decimal openingFloat, string? notes = null)
    {
        if (openedByStaffId <= 0) throw new DomainException("Staff id is required.");
        if (openingFloat < 0) throw new DomainException("Opening float cannot be negative.");

        OpenedByStaffId = openedByStaffId;
        OpeningFloat = openingFloat;
        Notes = notes;
        OpenedAtUtc = DateTime.UtcNow;
        Status = "Open";
    }

    public void Close(int closedByStaffId, decimal closingAmount, decimal expectedCash, string? notes = null)
    {
        if (!IsOpen) throw new DomainException("Cash drawer session is already closed.");
        if (closedByStaffId <= 0) throw new DomainException("Staff id is required.");
        if (closingAmount < 0) throw new DomainException("Closing amount cannot be negative.");

        ClosedByStaffId = closedByStaffId;
        ClosingAmount = closingAmount;
        ExpectedCash = expectedCash;
        ClosedAtUtc = DateTime.UtcNow;
        Status = "Closed";
        if (!string.IsNullOrWhiteSpace(notes))
            Notes = notes;
    }

    public decimal? Variance =>
        ClosingAmount.HasValue && ExpectedCash.HasValue
            ? ClosingAmount.Value - ExpectedCash.Value
            : null;
}