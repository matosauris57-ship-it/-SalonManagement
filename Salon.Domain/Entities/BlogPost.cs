using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public class BlogPost
{
    public const string DraftStatus = "Draft";
    public const string PublishedStatus = "Published";

    public int Id { get; private set; }
    public int CategoryId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Excerpt { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string AuthorName { get; private set; } = string.Empty;
    public string Tags { get; private set; } = string.Empty;
    public string? CoverFileName { get; private set; }
    public string? CoverContentType { get; private set; }
    public string? AuthorPhotoFileName { get; private set; }
    public string? AuthorPhotoContentType { get; private set; }
    public bool ShowAuthorPhoto { get; private set; }
    public string Status { get; private set; } = DraftStatus;
    public DateTime PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    protected BlogPost() { }

    public BlogPost(
        int categoryId,
        string title,
        string slug,
        string excerpt,
        string body,
        string authorName,
        string tags,
        bool published,
        DateTime publishedAt,
        string? coverFileName,
        string? coverContentType)
    {
        Apply(categoryId, title, slug, excerpt, body, authorName, tags, published, publishedAt);
        CreatedAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(coverFileName))
            SetCover(coverFileName, coverContentType ?? "image/jpeg");
    }

    public void Edit(
        int categoryId,
        string title,
        string excerpt,
        string body,
        string authorName,
        string tags,
        bool published,
        DateTime publishedAt)
    {
        Apply(categoryId, title, Slug, excerpt, body, authorName, tags, published, publishedAt);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetCover(string fileName, string contentType)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("Cover is required.", "Falta la imagen de portada.");
        CoverFileName = fileName;
        CoverContentType = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearCover()
    {
        CoverFileName = null;
        CoverContentType = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAuthorPhoto(string fileName, string contentType)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("Author photo is required.", "Falta la foto de la estilista.");
        AuthorPhotoFileName = fileName;
        AuthorPhotoContentType = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearAuthorPhoto()
    {
        AuthorPhotoFileName = null;
        AuthorPhotoContentType = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetShowAuthor(bool show)
    {
        ShowAuthorPhoto = show;
        UpdatedAt = DateTime.UtcNow;
    }

    private void Apply(
        int categoryId,
        string title,
        string slug,
        string excerpt,
        string body,
        string authorName,
        string tags,
        bool published,
        DateTime publishedAt)
    {
        if (categoryId <= 0)
            throw new DomainException("Category is required.", "Elige una categoría.");

        var heading = title.Trim();
        if (string.IsNullOrWhiteSpace(heading))
            throw new DomainException("Title is required.", "Escribe el título.");
        if (heading.Length > 160)
            throw new DomainException("Title is too long.", "El título no puede superar 160 caracteres.");

        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 180)
            throw new DomainException("Slug is invalid.", "El título no sirve para el enlace.");

        var lead = excerpt.Trim();
        if (string.IsNullOrWhiteSpace(lead))
            throw new DomainException("Excerpt is required.", "Escribe un resumen corto.");
        if (lead.Length > 400)
            throw new DomainException("Excerpt is too long.", "El resumen no puede superar 400 caracteres.");

        var text = body.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Body is required.", "Escribe el artículo.");
        if (text.Length > 40000)
            throw new DomainException("Body is too long.", "El artículo es demasiado largo.");

        var author = authorName.Trim();
        if (string.IsNullOrWhiteSpace(author))
            throw new DomainException("Author is required.", "Indica quién lo firma.");
        if (author.Length > 80)
            throw new DomainException("Author is too long.", "El nombre no puede superar 80 caracteres.");

        if (tags.Length > 300)
            throw new DomainException("Tags are too long.", "Las etiquetas no pueden superar 300 caracteres.");

        CategoryId = categoryId;
        Title = heading;
        Slug = slug;
        Excerpt = lead;
        Body = text;
        AuthorName = author;
        Tags = tags;
        Status = published ? PublishedStatus : DraftStatus;
        PublishedAt = publishedAt == default ? DateTime.UtcNow : publishedAt;
    }
}
