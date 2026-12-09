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

    public async Task SendVisitRequestAsync(VisitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            throw new DomainException("Request is missing.", "Faltan los datos de la solicitud.");

        var name = Clean(request.Name, 80);
        var email = Clean(request.Email, 120);
        var phone = Clean(request.Phone, 30);
        var service = Clean(request.Service, 80);
        var date = Clean(request.Date, 20);
        var time = Clean(request.Time, 10);

        if (name.Length < 2)
            throw new DomainException("Name is required.", "Escribe tu nombre.");
        if (!IsAddress(email))
            throw new DomainException("Email is invalid.", "Escribe un correo válido.");

        var plan = _templates.Plan(EmailPurpose.Requested);
        if (!plan.SmtpReady)
        {
            throw new DomainException(
                "SMTP is not configured.",
                "Ahora no podemos recibir la solicitud por aquí. Llama al salón.");
        }

        var detail = $"""
            {name} pidió una hora desde el sitio.

            Correo: {email}
            Teléfono: {(phone.Length == 0 ? "No lo dejó" : phone)}
            Servicio: {(service.Length == 0 ? "No lo eligió" : service)}
            Fecha preferida: {(date.Length == 0 ? "No la eligió" : date)}
            Hora preferida: {(time.Length == 0 ? "No la eligió" : time)}

            Esto todavía no es una cita. Confírmala en la agenda.
            """;

        try
        {
            using var salon = new MailMessage
            {
                From = new MailAddress(plan.FromAddress, plan.FromName),
                Subject = $"Solicitud de cita de {name}",
                Body = detail,
                IsBodyHtml = false
            };
            salon.To.Add(new MailAddress(plan.FromAddress, plan.FromName));
            salon.ReplyToList.Add(new MailAddress(email, name));
            await SendAsync(plan, salon, cancellationToken);
        }
        catch (Exception ex) when (ex is not DomainException && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "No se pudo enviar la solicitud de cita al salón.");
            throw new DomainException(
                ex.Message,
                "No se pudo enviar la solicitud. Revisa el servidor de correo en Configuración.");
        }

        try
        {
            var values = new Dictionary<string, string>
            {
                ["cliente"] = name,
                ["servicio"] = service.Length == 0 ? "el servicio que elijas" : service,
                ["fecha"] = date.Length == 0 ? "la fecha que acordemos" : date,
                ["hora"] = time.Length == 0 ? "la hora que acordemos" : time,
                ["telefono"] = phone
            };
            var subject = plan.Template is null
                ? "Recibimos tu solicitud de cita"
                : EmailTemplateRenderer.Apply(plan.Template.Subject, values);
            var body = plan.Template is null
                ? $"""
                    Hola {name},

                    Recibimos tu solicitud. Todavía no es una cita confirmada. Te escribiremos para acordar la hora.

                    Servicio: {values["servicio"]}
                    Fecha preferida: {values["fecha"]}
                    Hora preferida: {values["hora"]}
                    """
                : EmailTemplateRenderer.Apply(plan.Template.Body, values);

            using var guest = new MailMessage
            {
                From = new MailAddress(plan.FromAddress, plan.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            guest.To.Add(new MailAddress(email, name));
            await SendAsync(plan, guest, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "La solicitud llegó al salón, pero no se pudo confirmar al visitante.");
        }
    }

    public bool Ready(EmailPurpose purpose)
    {
        var plan = _templates.Plan(purpose);
        return plan.Template is not null && plan.SmtpReady;
    }

    public async Task<bool> TrySendCustomerAsync(
        EmailPurpose purpose,
        string customerName,
        string email,
        IReadOnlyDictionary<string, string>? values,
        CancellationToken cancellationToken = default)
    {
        if (!IsAddress(email))
            return false;

        var plan = _templates.Plan(purpose);
        if (plan.Template is null || !plan.SmtpReady)
            return false;

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["cliente"] = Clean(customerName, 80)
        };
        if (values is not null)
        {
            foreach (var pair in values)
                map[pair.Key] = pair.Value ?? "";
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(plan.FromAddress, plan.FromName),
                Subject = EmailTemplateRenderer.Apply(plan.Template.Subject, map),
                Body = EmailTemplateRenderer.Apply(plan.Template.Body, map),
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(email.Trim(), map["cliente"]));
            await SendAsync(plan, message, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "No se pudo enviar el correo de {Purpose} a {Email}.", purpose, email);
            return false;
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

    private static string Clean(string? value, int max)
    {
        var text = (value ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        return text.Length <= max ? text : text[..max];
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
