using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>Oferta del salón. Al crearla se avisa por correo a los clientes.</summary>
public class Promotion
{
    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Detail { get; private set; } = string.Empty;
    public DateTime? StartsOn { get; private set; }
    public DateTime? EndsOn { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? MailedAt { get; private set; }
    public int MailedCount { get; private set; }

    protected Promotion() { }

    public Promotion(string? title, string? detail, DateTime? startsOn, DateTime? endsOn, bool active)
    {
        Apply(title, detail, startsOn, endsOn, active);
        CreatedAt = DateTime.UtcNow;
    }

    public void Apply(string? title, string? detail, DateTime? startsOn, DateTime? endsOn, bool active)
    {
        var name = (title ?? string.Empty).Trim();
        if (name.Length is < 2 or > 80)
            throw new DomainException("Title length.", "El título necesita entre 2 y 80 caracteres.");

        var about = (detail ?? string.Empty).Trim();
        if (about.Length > 500)
            throw new DomainException("Detail length.", "El detalle no puede pasar de 500 caracteres.");

        var start = startsOn?.Date;
        var end = endsOn?.Date;
        if (start is not null && end is not null && end < start)
            throw new DomainException("Dates.", "La fecha final no puede ser anterior a la de inicio.");

        Title = name;
        Detail = about;
        StartsOn = start;
        EndsOn = end;
        IsActive = active;
    }

    public void MarkMailed(int count, DateTime utc)
    {
        MailedCount = count < 0 ? 0 : count;
        MailedAt = utc;
    }
}
