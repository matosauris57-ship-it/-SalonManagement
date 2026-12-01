using System.Globalization;
using System.Net;
using System.Net.Mail;
using Salon.Application.Email;
using Salon.Domain.Common;
using Salon.Domain.Interfaces;

namespace Salon.API.Email;

/// <summary>
/// Envía la plantilla activa al correo del cliente. Un fallo de correo no deshace la cita.
/// </summary>
public sealed class SmtpBookingMailer : IBookingMailer
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private readonly IEmailTemplateStore _templates;
    private readonly IBookingRepository _bookings;
    private readonly ICustomerRepository _customers;
    private readonly IStaffRepository _staff;
    private readonly IServiceRepository _services;
    private readonly ILogger<SmtpBookingMailer> _logger;

    public SmtpBookingMailer(
        IEmailTemplateStore templates,
        IBookingRepository bookings,
        ICustomerRepository customers,
        IStaffRepository staff,
        IServiceRepository services,
        ILogger<SmtpBookingMailer> logger)
    {
        _templates = templates;
        _bookings = bookings;
        _customers = customers;
        _staff = staff;
        _services = services;
        _logger = logger;
    }

    public async Task NotifyAsync(int bookingId, EmailPurpose purpose, CancellationToken cancellationToken = default)
    {
        try
        {
            var plan = _templates.Plan(purpose);
            if (plan.Template is null)
            {
                _logger.LogInformation(
                    "No hay plantilla activa para {Purpose}. No se envió correo de la cita {BookingId}.",
                    purpose, bookingId);
                return;
            }

            if (!plan.SmtpReady)
            {
                _logger.LogInformation(
                    "El correo saliente no está configurado. No se envió la plantilla de {Purpose} para la cita {BookingId}.",
                    purpose, bookingId);
                return;
            }

            var booking = await _bookings.GetByIdAsync(bookingId);
            if (booking is null)
                return;

            var customer = await _customers.GetByIdAsync(booking.CustomerId);
            if (customer is null || string.IsNullOrWhiteSpace(customer.Email))
            {
                _logger.LogInformation(
                    "El cliente de la cita {BookingId} no tiene correo. No se envió el aviso.",
                    bookingId);
                return;
            }

            var staff = await _staff.GetByIdAsync(booking.StaffId);
            var service = await _services.GetByIdAsync(booking.ServiceId);

            var values = new Dictionary<string, string>
            {
                ["cliente"] = customer.FullName,
                ["fecha"] = booking.BookingDate.ToString("dddd d 'de' MMMM yyyy", Spanish),
                ["hora"] = booking.StartTime.ToString(@"hh\:mm"),
                ["horafin"] = booking.EndTime.ToString(@"hh\:mm"),
                ["servicio"] = service?.Name ?? "Servicio",
                ["profesional"] = staff?.FullName ?? "Profesional",
                ["precio"] = $"R {booking.TotalPrice:0.00}",
                ["notas"] = booking.Notes ?? ""
            };

            using var message = new MailMessage
            {
                From = new MailAddress(plan.FromAddress, plan.FromName),
                Subject = EmailTemplateRenderer.Apply(plan.Template.Subject, values),
                Body = EmailTemplateRenderer.Apply(plan.Template.Body, values),
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(customer.Email, customer.FullName));
            await SendAsync(plan, message, cancellationToken);

            _logger.LogInformation(
                "Correo de {Purpose} enviado para la cita {BookingId}.",
                purpose, bookingId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "No se pudo enviar el correo de {Purpose} para la cita {BookingId}.", purpose, bookingId);
        }
    }

    public async Task SendTestAsync(string to, CancellationToken cancellationToken = default)
    {
        if (!IsAddress(to))
        {
            throw new DomainException(
                "Test recipient is invalid.",
                "Escribe un correo válido para la prueba.");
        }

        var plan = _templates.Plan(EmailPurpose.Saved);
        if (!plan.SmtpReady)
        {
            throw new DomainException(
                "SMTP is not configured.",
                "Guarda el servidor y el correo remitente antes de enviar la prueba.");
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(plan.FromAddress, plan.FromName),
                Subject = "Prueba de correo del salón",
                Body = "Este mensaje confirma que el envío SMTP quedó configurado. Las citas usarán estos mismos datos.",
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(to.Trim()));
            await SendAsync(plan, message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Falló el correo de prueba SMTP.");
            throw new DomainException(
                ex.Message,
                "No se pudo enviar la prueba. Revisa el servidor, el puerto, el usuario y la contraseña.");
        }
    }

    private static async Task SendAsync(EmailDispatchPlan plan, MailMessage message, CancellationToken cancellationToken)
    {
#pragma warning disable SYSLIB0014
        using var client = new SmtpClient(plan.Host, plan.Port)
        {
            EnableSsl = plan.EnableSsl,
            Timeout = 15000,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
#pragma warning restore SYSLIB0014

        if (!string.IsNullOrWhiteSpace(plan.UserName))
            client.Credentials = new NetworkCredential(plan.UserName, plan.Password);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(message, timeout.Token);
    }

    private static bool IsAddress(string value)
    {
        try
        {
            _ = new MailAddress(value);
            return value.Contains('@');
        }
        catch
        {
            return false;
        }
    }
}
