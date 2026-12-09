using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public class BlogCategory
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;

    protected BlogCategory() { }

    public BlogCategory(string name, string slug)
    {
        var text = name.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Category name is required.", "Escribe el nombre de la categoría.");
        if (text.Length > 60)
            throw new DomainException("Category name is too long.", "El nombre no puede superar 60 caracteres.");
        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 80)
            throw new DomainException("Category slug is invalid.", "Ese nombre no sirve para el enlace.");

        Name = text;
        Slug = slug;
    }
}
