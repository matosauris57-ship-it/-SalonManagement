namespace Salon.Application.Email;

public interface IBookingMailer
{
    Task NotifyAsync(int bookingId, EmailPurpose purpose, CancellationToken cancellationToken = default);

    /// <summary>Envía un correo de prueba con la configuración SMTP guardada.</summary>
    Task SendTestAsync(string to, CancellationToken cancellationToken = default);
}
