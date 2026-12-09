using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Publicación de una clienta en el sitio del salón. No se muestra hasta que el equipo la aprueba.
/// </summary>
public class LookPost
{
    public const string PendingStatus = "Pending";
    public const string ApprovedStatus = "Approved";
    public const string RejectedStatus = "Rejected";

    public int Id { get; private set; }
    public string AuthorName { get; private set; } = string.Empty;
    public string Caption { get; private set; } = string.Empty;
    public string StoredFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public string Status { get; private set; } = PendingStatus;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    protected LookPost() { }

    public LookPost(string authorName, string caption, string storedFileName, string contentType)
    {
        var name = authorName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Author is required.", "Indica tu nombre.");
        if (name.Length > 80)
            throw new DomainException("Author is too long.", "El nombre no puede superar 80 caracteres.");

        var text = caption.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Caption is required.", "Escribe unas palabras sobre el look.");
        if (text.Length > 500)
            throw new DomainException("Caption is too long.", "El texto no puede superar 500 caracteres.");
        if (string.IsNullOrWhiteSpace(storedFileName))
            throw new DomainException("File is required.", "Adjunta una imagen.");

        AuthorName = name;
        Caption = text;
        StoredFileName = storedFileName;
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;
        Status = PendingStatus;
        CreatedAt = DateTime.UtcNow;
    }

    public void Approve()
    {
        if (Status != PendingStatus)
            throw new DomainException("Look is not pending.", "Esta publicación ya fue revisada.");
        Status = ApprovedStatus;
        ReviewedAt = DateTime.UtcNow;
    }

    public void Reject()
    {
        if (Status != PendingStatus)
            throw new DomainException("Look is not pending.", "Esta publicación ya fue revisada.");
        Status = RejectedStatus;
        ReviewedAt = DateTime.UtcNow;
    }
}
