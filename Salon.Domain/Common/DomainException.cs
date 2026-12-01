namespace Salon.Domain.Common;

/// <summary>
/// Thrown when a business rule inside a domain entity is violated.
/// Global exception middleware maps this → HTTP 400 Bad Request.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Texto listo para mostrar en pantalla. Si es null, la API traduce <see cref="Exception.Message"/>.
    /// </summary>
    public string? UserMessage { get; }

    public DomainException(string message) : base(message) { }

    public DomainException(string message, string userMessage) : base(message)
    {
        UserMessage = userMessage;
    }
}