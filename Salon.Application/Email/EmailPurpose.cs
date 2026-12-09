namespace Salon.Application.Email;

/// <summary>Momento en el que se envía la plantilla.</summary>
public enum EmailPurpose
{
    /// <summary>La cita acaba de quedar guardada.</summary>
    Saved = 1,

    /// <summary>La cita pasó a confirmada.</summary>
    Confirmed = 2,

    /// <summary>Cambió la fecha, la hora, el servicio o el profesional.</summary>
    Updated = 3,

    /// <summary>La cita quedó cancelada.</summary>
    Cancelled = 4,

    /// <summary>Alguien pidió hora desde el sitio, sin cita guardada todavía.</summary>
    Requested = 5,

    /// <summary>Es el cumpleaños del cliente.</summary>
    Birthday = 6,

    /// <summary>El salón acaba de publicar una oferta.</summary>
    Offer = 7
}
