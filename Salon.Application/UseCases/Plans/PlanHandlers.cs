using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Plans;

public class PlanServiceItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class PlanDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string Status { get; set; } = "Active";
    public int[] ServiceIds { get; set; } = [];
    public PlanServiceItemDto[] Services { get; set; } = [];
}

public class SavePlanCommand
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? Status { get; set; }
    public List<int> ServiceIds { get; set; } = [];
}

public class GetPlansHandler
{
    private readonly IPlanRepository _plans;
    private readonly IServiceRepository _services;

    public GetPlansHandler(IPlanRepository plans, IServiceRepository services)
    {
        _plans = plans;
        _services = services;
    }

    public async Task<IReadOnlyList<PlanDto>> Handle()
    {
        var plans = await _plans.GetAllAsync();
        var names = (await _services.GetAllAsync()).ToDictionary(s => s.Id, s => s.Name);
        return plans.Select(plan => Map(plan, names)).ToList();
    }

    internal static PlanDto Map(Plan plan, IReadOnlyDictionary<int, string> names)
    {
        var ids = plan.Services.Select(s => s.ServiceId).ToArray();
        return new PlanDto
        {
            Id = plan.Id,
            Name = plan.Name,
            Description = plan.Description,
            Price = plan.Price,
            Status = plan.Status,
            ServiceIds = ids,
            Services = ids
                .Where(names.ContainsKey)
                .Select(id => new PlanServiceItemDto { Id = id, Name = names[id] })
                .ToArray(),
        };
    }
}

public class CreatePlanHandler
{
    private readonly IPlanRepository _plans;
    private readonly IServiceRepository _services;

    public CreatePlanHandler(IPlanRepository plans, IServiceRepository services)
    {
        _plans = plans;
        _services = services;
    }

    public async Task<PlanDto> Handle(SavePlanCommand command)
    {
        var ids = command.ServiceIds ?? [];
        var names = await ExistingServicesAsync(ids);
        var plan = new Plan(command.Name, command.Price, command.Description ?? "", ids);
        await _plans.AddAsync(plan);
        return GetPlansHandler.Map(plan, names);
    }

    private async Task<Dictionary<int, string>> ExistingServicesAsync(IReadOnlyCollection<int> ids)
    {
        var catalog = (await _services.GetAllAsync()).ToDictionary(s => s.Id, s => s.Name);
        if (ids.Any(id => !catalog.ContainsKey(id)))
            throw new DomainException(
                "Unknown services.",
                "Alguno de los servicios no existe en esta sucursal.");
        return catalog;
    }
}

public class UpdatePlanHandler
{
    private readonly IPlanRepository _plans;
    private readonly IServiceRepository _services;

    public UpdatePlanHandler(IPlanRepository plans, IServiceRepository services)
    {
        _plans = plans;
        _services = services;
    }

    public async Task<PlanDto> Handle(int id, SavePlanCommand command)
    {
        var plan = await _plans.GetByIdAsync(id)
            ?? throw new NotFoundException("Plan", id);

        var ids = command.ServiceIds ?? [];
        var catalog = (await _services.GetAllAsync()).ToDictionary(s => s.Id, s => s.Name);
        if (ids.Any(serviceId => !catalog.ContainsKey(serviceId)))
            throw new DomainException(
                "Unknown services.",
                "Alguno de los servicios no existe en esta sucursal.");

        plan.Update(
            command.Name,
            command.Price,
            command.Description ?? "",
            string.IsNullOrWhiteSpace(command.Status) ? plan.Status : command.Status,
            ids);

        await _plans.SaveAsync();
        return GetPlansHandler.Map(plan, catalog);
    }
}

public class DeletePlanHandler
{
    private readonly IPlanRepository _plans;

    public DeletePlanHandler(IPlanRepository plans) => _plans = plans;

    public async Task Handle(int id)
    {
        var plan = await _plans.GetByIdAsync(id)
            ?? throw new NotFoundException("Plan", id);
        await _plans.DeleteAsync(plan);
    }
}
