namespace Salon.Application.Email;

/// <summary>Momento en el que se envía la plantilla.</summary>
public enum EmailPurpose
{
    /// <summary>La cita acaba de quedar guardada.</summary>
    Saved = 1,

    /// <summary>La cita pasó a confirmada.</summary>
    Confirmed = 2
}
