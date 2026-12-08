namespace Salon.Domain.Interfaces;

/// <summary>Branch selected for the current request. 1 is the original salon.</summary>
public interface ICurrentBranch
{
    int BranchId { get; }
    void Use(int branchId);
}
