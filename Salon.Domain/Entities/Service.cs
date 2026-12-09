using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Represents a salon service (e.g. Haircut, Colour, Treatment).
/// All business rules live here — no outside layer can put this into a bad state.
/// </summary>
public class Service : AuditableEntity, IBelongsToBranch
{
    /// <summary>Database primary key.</summary>
    public int Id { get; private set; }
    public int BranchId { get; private set; }

    public void AssignBranch(int branchId)
    {
        if (branchId <= 0)
            throw new DomainException("Branch is required.", "Elige una sucursal.");
        BranchId = branchId;
    }

    /// <summary>Name of the service, e.g. "Haircut". Required, max 200 characters.</summary>
    public string Name { get; private set; } = default!;

    /// <summary>Optional description shown to customers.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>How long the service takes in minutes. Must be greater than 0.</summary>
    public int DurationMinutes { get; private set; }

    /// <summary>Selling price. Cannot be negative.</summary>
    public decimal BasePrice { get; private set; }

    /// <summary>Active or Inactive. Inactive services cannot be booked.</summary>
    public string Status { get; private set; } = "Active";

    /// <summary>Optional category grouping (Hair, Nails, Spa, ...).</summary>
    public int? CategoryId { get; private set; }

    /// <summary>
    /// Portion of one loyalty star granted when this service is completed. 0 to 100.
    /// 100 fills one star.
    /// </summary>
    public int StarPercent { get; private set; }

    /// <summary>Navigation to category.</summary>
    public ServiceCategory? Category { get; private set; }

    /// <summary>Required by EF Core. Do not call directly.</summary>
    protected Service() { }

    /// <summary>
    /// Creates a new active service.
    /// </summary>
    /// <param name="name">Service name. Required.</param>
    /// <param name="durationMinutes">Duration in minutes. Must be greater than 0.</param>
    /// <param name="basePrice">Selling price. Cannot be negative.</param>
    /// <param name="description">Optional description.</param>
    /// <param name="categoryId">Optional service category.</param>
    /// <param name="starPercent">Percent of one loyalty star granted when the service is completed. 0 to 100.</param>
    /// <exception cref="DomainException">Thrown when any business rule is violated.</exception>
    public Service(string name, int durationMinutes, decimal basePrice, string description = "", int? categoryId = null, int starPercent = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Service name is required.");
        if (durationMinutes <= 0)
            throw new DomainException("Duration must be greater than 0.");
        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative.");
        EnsureStarPercent(starPercent);

        Name = name;
        DurationMinutes = durationMinutes;
        BasePrice = basePrice;
        Description = description;
        CategoryId = categoryId;
        StarPercent = starPercent;
    }

    /// <summary>
    /// Updates the editable fields of this service.
    /// Can be called regardless of Status — even Inactive services can be corrected.
    /// Cannot be called on a soft-deleted service.
    /// </summary>
    /// <param name="name">New name. Required.</param>
    /// <param name="durationMinutes">New duration. Must be greater than 0.</param>
    /// <param name="basePrice">New price. Cannot be negative.</param>
    /// <param name="description">New description, or empty string to clear.</param>
    /// <param name="starPercent">Percent of one loyalty star granted when the service is completed. 0 to 100.</param>
    /// <exception cref="DomainException">Thrown when the service is deleted or a rule is violated.</exception>
    public void Update(string name, int durationMinutes, decimal basePrice, string description = "", int? categoryId = null, int starPercent = 0)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted service.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Service name is required.");
        if (durationMinutes <= 0)
            throw new DomainException("Duration must be greater than 0.");
        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative.");
        EnsureStarPercent(starPercent);

        Name = name;
        DurationMinutes = durationMinutes;
        BasePrice = basePrice;
        Description = description;
        CategoryId = categoryId;
        StarPercent = starPercent;
    }

    private static void EnsureStarPercent(int starPercent)
    {
        if (starPercent < 0 || starPercent > 100)
            throw new DomainException(
                "Star percent must be between 0 and 100.",
                "El porcentaje de la estrellita debe estar entre 0 y 100.");
    }

    /// <summary>
    /// Sets the service status to Active or Inactive.
    /// Inactive services should not be offered for new bookings.
    /// </summary>
    /// <param name="status">Must be "Active" or "Inactive".</param>
    /// <exception cref="DomainException">Thrown when the status value is not recognised.</exception>
    public void SetStatus(string status)
    {
        if (status != "Active" && status != "Inactive")
            throw new DomainException("Status must be Active or Inactive.");
        Status = status;
    }

    public void AssignCategory(int? categoryId) => CategoryId = categoryId;
}