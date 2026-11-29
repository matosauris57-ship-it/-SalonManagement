using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Groups salon services (e.g. Hair, Nails, Spa).
/// </summary>
public class ServiceCategory : AuditableEntity
{
    public int Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    protected ServiceCategory() { }

    public ServiceCategory(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Category name is required.");

        Name = name.Trim();
        Description = description?.Trim();
        IsActive = true;
    }

    public void Update(string name, string? description)
    {
        if (IsDeleted) throw new DomainException("Cannot update a deleted category.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Category name is required.");
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
