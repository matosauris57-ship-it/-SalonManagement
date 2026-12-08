namespace Salon.Domain.Common;

/// <summary>Operational record that belongs to one salon branch.</summary>
public interface IBelongsToBranch
{
    int BranchId { get; }
    void AssignBranch(int branchId);
}
