using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>Something the salon offers in exchange for loyalty points.</summary>
public class RewardOffer
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int PointCost { get; private set; }
    public bool IsActive { get; private set; }
    public string? ImageFileName { get; private set; }
    public string? ImageContentType { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected RewardOffer() { }

    public RewardOffer(string name, string? description, int pointCost, bool active, int sortOrder)
    {
        Apply(name, description, pointCost, active, sortOrder);
        CreatedAt = DateTime.UtcNow;
    }

    public void Apply(string name, string? description, int pointCost, bool active, int sortOrder)
    {
        var clean = (name ?? string.Empty).Trim();
        if (clean.Length is < 2 or > 80)
            throw new DomainException("Name length.", "El nombre necesita entre 2 y 80 caracteres.");

        var about = (description ?? string.Empty).Trim();
        if (about.Length > 400)
            throw new DomainException("Description length.", "La descripción no puede pasar de 400 caracteres.");

        if (pointCost is < 1 or > 100)
            throw new DomainException("Point cost.", "El costo va de 1 a 100 puntos.");

        if (sortOrder is < 0 or > 999)
            throw new DomainException("Sort.", "El orden va de 0 a 999.");

        Name = clean;
        Description = about;
        PointCost = pointCost;
        IsActive = active;
        SortOrder = sortOrder;
    }

    public void SetImage(string fileName, string contentType)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 80
            || string.IsNullOrWhiteSpace(contentType) || contentType.Length > 100)
            throw new DomainException("Image name.", "No se pudo guardar la imagen.");

        ImageFileName = fileName;
        ImageContentType = contentType;
    }

    public string? ClearImage()
    {
        var previous = ImageFileName;
        ImageFileName = null;
        ImageContentType = null;
        return previous;
    }
}
