namespace Salon.Application.Email;

/// <summary>Solicitud de hora desde el sitio público. Todavía no es una cita.</summary>
public sealed class VisitRequest
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Service { get; set; }
    public string? Date { get; set; }
    public string? Time { get; set; }
}
