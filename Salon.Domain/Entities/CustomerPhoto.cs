using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Foto del trabajo realizado a un cliente. Se muestra en la galería de su historial.
/// </summary>
public class CustomerPhoto
{
    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public string Caption { get; private set; } = string.Empty;
    public string StoredFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public DateTime TakenOn { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Customer? Customer { get; private set; }

    protected CustomerPhoto() { }

    public CustomerPhoto(int customerId, string caption, string storedFileName, string contentType, DateTime takenOn)
    {
        if (customerId <= 0)
            throw new DomainException("Customer is required.", "Elige un cliente.");
        if (string.IsNullOrWhiteSpace(caption))
            throw new DomainException("Caption is required.", "Indica de qué es la imagen.");

        var text = caption.Trim();
        if (text.Length > 200)
            throw new DomainException("Caption is too long.", "La descripción no puede superar 200 caracteres.");
        if (string.IsNullOrWhiteSpace(storedFileName))
            throw new DomainException("File is required.", "Adjunta una imagen.");

        CustomerId = customerId;
        Caption = text;
        StoredFileName = storedFileName;
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;
        TakenOn = takenOn.Date;
        CreatedAt = DateTime.UtcNow;
    }
}
