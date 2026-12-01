namespace Salon.Application.Email;

public sealed class EmailTemplateDraft
{
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsActive { get; set; }
}

public sealed class EmailTemplateItem
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class SmtpPublicSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "";
    public bool EnableSsl { get; set; } = true;
    public bool PasswordSet { get; set; }
    public bool Ready { get; set; }
}

public sealed class SmtpSettingsDraft
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = "";

    /// <summary>Vacío conserva la contraseña ya guardada.</summary>
    public string? Password { get; set; }

    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "";
    public bool EnableSsl { get; set; } = true;
}

public sealed class EmailCatalog
{
    public SmtpPublicSettings Smtp { get; set; } = new();
    public List<EmailTemplateItem> Templates { get; set; } = [];
}

/// <summary>Datos que el enviador necesita. Incluye la contraseña SMTP.</summary>
public sealed class EmailDispatchPlan
{
    public EmailTemplateItem? Template { get; init; }
    public bool SmtpReady { get; init; }
    public string Host { get; init; } = "";
    public int Port { get; init; }
    public string UserName { get; init; } = "";
    public string Password { get; init; } = "";
    public string FromAddress { get; init; } = "";
    public string FromName { get; init; } = "";
    public bool EnableSsl { get; init; }
}
