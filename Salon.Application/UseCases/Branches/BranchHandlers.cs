using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Branches;

public class BranchDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
}

public class SaveBranchCommand
{
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public string? Phone { get; set; }
}

public class GetBranchesHandler
{
    private readonly IBranchRepository _branches;
    public GetBranchesHandler(IBranchRepository branches) => _branches = branches;

    public async Task<IReadOnlyList<BranchDto>> Handle()
        => (await _branches.GetAllAsync()).Select(Map).ToList();

    internal static BranchDto Map(Branch branch) => new()
    {
        Id = branch.Id,
        Name = branch.Name,
        Address = branch.Address,
        Phone = branch.Phone,
        IsActive = branch.IsActive,
    };
}

public class CreateBranchHandler
{
    private readonly IBranchRepository _branches;
    public CreateBranchHandler(IBranchRepository branches) => _branches = branches;

    public async Task<BranchDto> Handle(SaveBranchCommand command)
    {
        var branch = new Branch(command.Name, command.Address, command.Phone);
        await _branches.AddAsync(branch);
        return GetBranchesHandler.Map(branch);
    }
}

public class UpdateBranchHandler
{
    private readonly IBranchRepository _branches;
    public UpdateBranchHandler(IBranchRepository branches) => _branches = branches;

    public async Task<BranchDto> Handle(int id, SaveBranchCommand command)
    {
        var branch = await _branches.GetByIdAsync(id)
            ?? throw new NotFoundException("Branch", id);
        branch.Update(command.Name, command.Address, command.Phone);
        await _branches.UpdateAsync(branch);
        return GetBranchesHandler.Map(branch);
    }
}

public class SetBranchActiveHandler
{
    private readonly IBranchRepository _branches;
    public SetBranchActiveHandler(IBranchRepository branches) => _branches = branches;

    public async Task<BranchDto> Handle(int id, bool active)
    {
        var all = await _branches.GetAllAsync();
        var branch = all.FirstOrDefault(b => b.Id == id)
            ?? throw new NotFoundException("Branch", id);

        if (!active && branch.IsActive && all.Count(b => b.IsActive) <= 1)
            throw new DomainException(
                "Cannot deactivate the last branch.",
                "Tiene que quedar al menos una sucursal activa.");

        if (active) branch.Activate();
        else branch.Deactivate();

        await _branches.UpdateAsync(branch);
        return GetBranchesHandler.Map(branch);
    }
}
