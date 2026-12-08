using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence.Services;

public class CurrentBranch : ICurrentBranch
{
    private int _branchId = 1;

    public int BranchId => _branchId;

    public void Use(int branchId)
    {
        if (branchId > 0)
            _branchId = branchId;
    }
}
