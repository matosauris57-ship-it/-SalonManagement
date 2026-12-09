using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// A priced package made of one or more salon services. Scoped to a branch.
/// </summary>
public class Plan : AuditableEntity, IBelongsToBranch
{
    public int Id { get; private set; }
    public int BranchId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal Price { get; private set; }
    public string Status { get; private set; } = "Active";

    private readonly List<PlanService> _services = new();
    public IReadOnlyCollection<PlanService> Services => _services;

    protected Plan() { }

    public Plan(string name, decimal price, string description, IReadOnlyCollection<int> serviceIds)
    {
        Apply(name, price, description, serviceIds);
        Status = "Active";
    }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }

    public void Update(string name, decimal price, string description, string status, IReadOnlyCollection<int> serviceIds)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted plan.", "No se puede editar un plan eliminado.");

        Apply(name, price, description, serviceIds);
        SetStatus(status);
    }

    public void SetStatus(string status)
    {
        if (status != "Active" && status != "Inactive")
            throw new DomainException("Status must be Active or Inactive.", "El estado tiene que ser Activo o Inactivo.");
        Status = status;
    }

    private void Apply(string name, decimal price, string description, IReadOnlyCollection<int> serviceIds)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Plan name is required.", "El plan necesita un nombre.");
        var trimmed = name.Trim();
        if (trimmed.Length > 200)
            throw new DomainException("Plan name is too long.", "El nombre del plan no puede pasar de 200 caracteres.");
        if (price < 0)
            throw new DomainException("Plan price cannot be negative.", "El precio del plan no puede ser negativo.");

        var detail = description?.Trim() ?? "";
        if (detail.Length > 1000)
            throw new DomainException("Plan description is too long.", "La descripción no puede pasar de 1000 caracteres.");

        if (serviceIds is null || serviceIds.Count == 0)
            throw new DomainException("A plan needs services.", "El plan tiene que incluir al menos un servicio.");
        if (serviceIds.Count != serviceIds.Distinct().Count())
            throw new DomainException("Duplicate services.", "No repitas el mismo servicio en el plan.");
        if (serviceIds.Any(id => id <= 0))
            throw new DomainException("Invalid service.", "Elige servicios válidos.");

        Name = trimmed;
        Price = price;
        Description = detail;

        _services.Clear();
        foreach (var id in serviceIds)
            _services.Add(new PlanService(id));
    }
}
