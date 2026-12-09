namespace Salon.Application.Email;

public interface IBookingMailer
{
    Task NotifyAsync(int bookingId, EmailPurpose purpose, CancellationToken cancellationToken = default);

    /// <summary>Envía un correo de prueba con la configuración SMTP guardada.</summary>
    Task SendTestAsync(string to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Avisa al salón de una solicitud del sitio y confirma la recepción a quien la envió.
    /// </summary>
    Task SendVisitRequestAsync(VisitRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hay plantilla activa y el servidor de correo está listo.</summary>
    bool Ready(EmailPurpose purpose);

    /// <summary>
    /// Envía una plantilla a un cliente. Devuelve false si falta correo, plantilla o servidor.
    /// </summary>
    Task<bool> TrySendCustomerAsync(
        EmailPurpose purpose,
        string customerName,
        string email,
        IReadOnlyDictionary<string, string>? values,
        CancellationToken cancellationToken = default);
}
