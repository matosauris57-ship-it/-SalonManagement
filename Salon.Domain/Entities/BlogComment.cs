using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public class BlogComment
{
    public int Id { get; private set; }
    public int PostId { get; private set; }
    public string AuthorName { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    protected BlogComment() { }

    public BlogComment(int postId, string authorName, string body)
    {
        if (postId <= 0)
            throw new DomainException("Post is required.", "Ese artículo no existe.");

        var name = authorName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Author is required.", "Escribe tu nombre.");
        if (name.Length > 80)
            throw new DomainException("Author is too long.", "El nombre no puede superar 80 caracteres.");

        var text = body.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Comment is required.", "Escribe el comentario.");
        if (text.Length > 500)
            throw new DomainException("Comment is too long.", "El comentario no puede superar 500 caracteres.");

        PostId = postId;
        AuthorName = name;
        Body = text;
        CreatedAt = DateTime.UtcNow;
    }
}
