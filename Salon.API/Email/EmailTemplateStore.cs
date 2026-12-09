using System.Net.Mail;
using System.Text.Json;
using Salon.Application.Email;
using Salon.Domain.Common;

namespace Salon.API.Email;

/// <summary>
/// Plantillas y datos SMTP en App_Data/email-templates.json.
/// La contraseña no sale en las respuestas de la API.
/// </summary>
public sealed class EmailTemplateStore : IEmailTemplateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _path;
    private readonly object _gate = new();
    private FileDocument _document;

    public EmailTemplateStore(IHostEnvironment env)
    {
        var folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "email-templates.json");
        _document = File.Exists(_path) ? ReadOrDefaults() : Defaults();
        EnsureSamples();
    }

    public EmailCatalog Get()
    {
        lock (_gate)
            return ToCatalog(_document);
    }

    public EmailTemplateItem Add(EmailTemplateDraft draft)
    {
        if (draft is null)
            throw new DomainException("Email template is missing.", "Faltan los datos de la plantilla.");

        var row = Build(Guid.NewGuid().ToString("N"), draft, DateTime.UtcNow);
        lock (_gate)
        {
            if (row.IsActive)
                DeactivateOthers(row.Purpose, row.Id);
            _document.Templates.Add(row);
            Persist();
            return ToItem(row);
        }
    }

    public EmailTemplateItem Update(string id, EmailTemplateDraft draft)
    {
        if (draft is null)
            throw new DomainException("Email template is missing.", "Faltan los datos de la plantilla.");

        var row = Build(id, draft, DateTime.UtcNow);
        lock (_gate)
        {
            var index = _document.Templates.FindIndex(t => t.Id == id);
            if (index < 0)
            {
                throw new DomainException(
                    "Email template was not found.",
                    "No encontramos esa plantilla.");
            }

            if (row.IsActive)
                DeactivateOthers(row.Purpose, row.Id);
            _document.Templates[index] = row;
            Persist();
            return ToItem(row);
        }
    }

    public void Delete(string id)
    {
        lock (_gate)
        {
            var removed = _document.Templates.RemoveAll(t => t.Id == id);
            if (removed == 0)
            {
                throw new DomainException(
                    "Email template was not found.",
                    "No encontramos esa plantilla.");
            }

            Persist();
        }
    }

    public void SaveSmtp(SmtpSettingsDraft draft)
    {
        if (draft is null)
            throw new DomainException("SMTP settings are missing.", "Faltan los datos de envío.");

        var host = (draft.Host ?? "").Trim();
        var user = (draft.UserName ?? "").Trim();
        var from = (draft.FromAddress ?? "").Trim();
        var fromName = (draft.FromName ?? "").Trim();

        if (host.Length > 200 || user.Length > 200 || from.Length > 200 || fromName.Length > 120)
        {
            throw new DomainException(
                "SMTP field is too long.",
                "Alguno de los datos del correo es demasiado largo.");
        }

        if (draft.Port is < 1 or > 65535)
        {
            throw new DomainException(
                "SMTP port is invalid.",
                "El puerto del servidor debe estar entre 1 y 65535.");
        }

        if (host.Length > 0 && !IsEmail(from))
        {
            throw new DomainException(
                "From address is invalid.",
                "Indica un correo de remitente válido, por ejemplo citas@salon.com.");
        }

        var password = draft.Password ?? "";
        if (password.Length > 200)
        {
            throw new DomainException(
                "SMTP password is too long.",
                "La contraseña del correo es demasiado larga.");
        }

        lock (_gate)
        {
            if (string.IsNullOrEmpty(password))
                password = _document.Smtp.Password;

            _document.Smtp = new FileSmtp
            {
                Host = host,
                Port = draft.Port,
                UserName = user,
                Password = password,
                FromAddress = from,
                FromName = fromName,
                EnableSsl = draft.EnableSsl
            };
            Persist();
        }
    }

    public EmailDispatchPlan Plan(EmailPurpose purpose)
    {
        var key = purpose.ToString();
        lock (_gate)
        {
            var template = _document.Templates
                .Where(t => t.IsActive && string.Equals(t.Purpose, key, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.UpdatedAtUtc)
                .FirstOrDefault();

            var smtp = _document.Smtp;
            return new EmailDispatchPlan
            {
                Template = template is null ? null : ToItem(template),
                SmtpReady = IsReady(smtp),
                Host = smtp.Host,
                Port = smtp.Port,
                UserName = smtp.UserName,
                Password = smtp.Password,
                FromAddress = smtp.FromAddress,
                FromName = string.IsNullOrWhiteSpace(smtp.FromName) ? "Salón" : smtp.FromName,
                EnableSsl = smtp.EnableSsl
            };
        }
    }

    private void DeactivateOthers(string purpose, string keepId)
    {
        foreach (var template in _document.Templates)
        {
            if (template.Id != keepId
                && template.IsActive
                && string.Equals(template.Purpose, purpose, StringComparison.OrdinalIgnoreCase))
            {
                template.IsActive = false;
            }
        }
    }

    private void Persist()
    {
        var json = JsonSerializer.Serialize(_document, JsonOptions);
        File.WriteAllText(_path, json);
    }

    private FileDocument ReadOrDefaults()
    {
        try
        {
            var json = File.ReadAllText(_path);
            var document = JsonSerializer.Deserialize<FileDocument>(json, JsonOptions);
            if (document?.Templates is null || document.Smtp is null)
                return Defaults();
            return document;
        }
        catch
        {
            return Defaults();
        }
    }

    private static FileDocument Defaults() => new()
    {
        Smtp = new FileSmtp(),
        Templates =
        [
            Sample(
                "Cita guardada",
                EmailPurpose.Saved,
                "Tu cita quedó guardada",
                """
                Hola {{cliente}},

                Hemos guardado tu cita. Todavía no está confirmada.

                Servicio: {{servicio}}
                Profesional: {{profesional}}
                Fecha: {{fecha}}
                Hora: {{hora}} a {{horaFin}}
                Precio: {{precio}}

                Te escribiremos de nuevo cuando la confirmemos.
                """),
            Sample(
                "Confirmación de cita",
                EmailPurpose.Confirmed,
                "Tu cita está confirmada",
                """
                Hola {{cliente}},

                Tu cita ya está confirmada.

                Servicio: {{servicio}}
                Profesional: {{profesional}}
                Fecha: {{fecha}}
                Hora: {{hora}} a {{horaFin}}
                Precio: {{precio}}

                Si necesitas cambiarla, responde a este correo.
                """),
            Sample(
                "Cita cambiada",
                EmailPurpose.Updated,
                "Tu cita cambió",
                """
                Hola {{cliente}},

                Cambiamos los datos de tu cita.

                Servicio: {{servicio}}
                Profesional: {{profesional}}
                Fecha: {{fecha}}
                Hora: {{hora}} a {{horaFin}}
                Precio: {{precio}}

                Si esta hora no te sirve, responde a este correo.
                """),
            Sample(
                "Cita cancelada",
                EmailPurpose.Cancelled,
                "Tu cita quedó cancelada",
                """
                Hola {{cliente}},

                Cancelamos esta cita:

                Servicio: {{servicio}}
                Profesional: {{profesional}}
                Fecha: {{fecha}}
                Hora: {{hora}} a {{horaFin}}

                Si quieres otra hora, responde a este correo.
                """),
            Sample(
                "Solicitud de cita",
                EmailPurpose.Requested,
                "Recibimos tu solicitud de cita",
                """
                Hola {{cliente}},

                Recibimos tu solicitud. Todavía no es una cita confirmada. Te escribiremos para acordar la hora.

                Servicio: {{servicio}}
                Fecha preferida: {{fecha}}
                Hora preferida: {{hora}}
                """),
            Sample(
                "Cumpleaños",
                EmailPurpose.Birthday,
                "Feliz cumpleaños, {{cliente}}",
                """
                Hola {{cliente}},

                El equipo del salón te desea un feliz cumpleaños.

                Si quieres celebrarlo con un rato para ti, responde a este correo y te buscamos hora.
                """),
            Sample(
                "Oferta",
                EmailPurpose.Offer,
                "Nueva oferta: {{oferta}}",
                """
                Hola {{cliente}},

                Tenemos una oferta para ti: {{oferta}}.

                {{detalle}}

                Vigencia: {{vigencia}}

                Si te interesa, responde a este correo o pasa por el salón.
                """)
        ]
    };

    private void EnsureSamples()
    {
        var changed = false;
        foreach (var sample in Defaults().Templates)
        {
            var exists = _document.Templates.Any(t =>
                string.Equals(t.Purpose, sample.Purpose, StringComparison.OrdinalIgnoreCase));
            if (exists)
                continue;

            _document.Templates.Add(sample);
            changed = true;
        }

        if (changed || !File.Exists(_path))
            Persist();
    }

    private static FileTemplate Sample(string name, EmailPurpose purpose, string subject, string body) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Name = name,
        Purpose = purpose.ToString(),
        Subject = subject,
        Body = body.Trim(),
        IsActive = true,
        UpdatedAtUtc = DateTime.UtcNow
    };

    private static FileTemplate Build(string id, EmailTemplateDraft draft, DateTime updatedAt)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new DomainException("Email template id is missing.", "Falta el identificador de la plantilla.");
        }

        var name = (draft.Name ?? "").Trim();
        var subject = (draft.Subject ?? "").Trim();
        var body = (draft.Body ?? "").Trim();

        if (name.Length is < 1 or > 80)
        {
            throw new DomainException(
                "Template name length is invalid.",
                "El nombre de la plantilla debe tener entre 1 y 80 caracteres.");
        }

        if (!Enum.TryParse<EmailPurpose>(draft.Purpose, ignoreCase: true, out var purpose))
        {
            throw new DomainException(
                "Unknown email template purpose.",
                "Elige el momento en el que se envía este aviso.");
        }

        if (subject.Length is < 1 or > 200 || subject.Contains('\n') || subject.Contains('\r'))
        {
            throw new DomainException(
                "Template subject length is invalid.",
                "El asunto debe tener entre 1 y 200 caracteres, en una sola línea.");
        }

        if (body.Length is < 1 or > 8000)
        {
            throw new DomainException(
                "Template body length is invalid.",
                "El mensaje debe tener entre 1 y 8000 caracteres.");
        }

        return new FileTemplate
        {
            Id = id,
            Name = name,
            Purpose = purpose.ToString(),
            Subject = subject,
            Body = body,
            IsActive = draft.IsActive,
            UpdatedAtUtc = updatedAt
        };
    }

    private static EmailCatalog ToCatalog(FileDocument document) => new()
    {
        Smtp = new SmtpPublicSettings
        {
            Host = document.Smtp.Host,
            Port = document.Smtp.Port == 0 ? 587 : document.Smtp.Port,
            UserName = document.Smtp.UserName,
            FromAddress = document.Smtp.FromAddress,
            FromName = document.Smtp.FromName,
            EnableSsl = document.Smtp.EnableSsl,
            PasswordSet = !string.IsNullOrEmpty(document.Smtp.Password),
            Ready = IsReady(document.Smtp)
        },
        Templates = document.Templates
            .OrderBy(t => t.Purpose)
            .ThenBy(t => t.Name)
            .Select(ToItem)
            .ToList()
    };

    private static EmailTemplateItem ToItem(FileTemplate row) => new()
    {
        Id = row.Id,
        Name = row.Name,
        Purpose = row.Purpose,
        Subject = row.Subject,
        Body = row.Body,
        IsActive = row.IsActive,
        UpdatedAtUtc = row.UpdatedAtUtc
    };

    private static bool IsReady(FileSmtp smtp) =>
        !string.IsNullOrWhiteSpace(smtp.Host) && IsEmail(smtp.FromAddress);

    private static bool IsEmail(string value)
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

    private sealed class FileDocument
    {
        public FileSmtp Smtp { get; set; } = new();
        public List<FileTemplate> Templates { get; set; } = [];
    }

    private sealed class FileSmtp
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromAddress { get; set; } = "";
        public string FromName { get; set; } = "";
        public bool EnableSsl { get; set; } = true;
    }

    private sealed class FileTemplate
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Purpose { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }
}
