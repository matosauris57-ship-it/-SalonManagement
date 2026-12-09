using System.Text.RegularExpressions;
using Salon.Domain.Common;

namespace Salon.Application.Common;

/// <summary>
/// Turns domain and infrastructure exceptions into a sentence a receptionist can read.
/// </summary>
public static class UserFacingMessages
{
    public static string For(Exception exception)
    {
        return exception switch
        {
            DomainException domain => domain.UserMessage ?? Translate(domain.Message),
            NotFoundException notFound => TranslateNotFound(notFound.Message),
            _ => Translate(exception.Message)
        };
    }

    public static string TranslateNotFound(string message)
    {
        var match = Regex.Match(message, @"^(?<name>\w+) with ID \d+ was not found\.$");
        if (!match.Success)
            return "No encontramos ese registro. Actualiza la página e inténtalo de nuevo.";

        var label = match.Groups["name"].Value switch
        {
            "Service" => "el servicio",
            "Staff" => "el profesional",
            "Customer" => "el cliente",
            "Booking" => "la cita",
            "Sale" => "la venta",
            "User" => "el usuario",
            "Product" => "el producto",
            "Branch" => "la sucursal",
            "Plan" => "el plan",
            "CustomerPhoto" => "la imagen",
            "LookPost" => "la publicación",
            _ => "el registro"
        };

        return $"No encontramos {label}. Actualiza la página e inténtalo de nuevo.";
    }

    public static string Translate(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "No se pudo completar la acción. Revisa los datos e inténtalo de nuevo.";

        foreach (var (fragment, spanish) in Rules)
        {
            if (message.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                return spanish;
        }

        return message;
    }

    private static readonly (string Fragment, string Spanish)[] Rules =
    [
        ("not available on Sunday", "No se puede reservar un domingo: el salón está cerrado. Si ese día debe abrir, cámbialo en Horario del salón."),
        ("not available on Monday", "No se puede reservar un lunes: no hay horario para ese día."),
        ("not available on Tuesday", "No se puede reservar un martes: no hay horario para ese día."),
        ("not available on Wednesday", "No se puede reservar un miércoles: no hay horario para ese día."),
        ("not available on Thursday", "No se puede reservar un jueves: no hay horario para ese día."),
        ("not available on Friday", "No se puede reservar un viernes: no hay horario para ese día."),
        ("not available on Saturday", "No se puede reservar un sábado: no hay horario para ese día."),
        ("falls outside", "Esa hora queda fuera del horario de trabajo. Elige una hora dentro de la jornada."),
        ("already booked", "Ese profesional ya tiene una cita en ese horario. Elige otra hora o otro profesional."),
        ("conflicts with an existing booking", "Ese horario choca con otra cita. Elige otra hora."),
        ("not qualified", "Ese profesional no realiza ese servicio. Elige otro servicio o otro profesional."),
        ("Service is not available", "Ese servicio no está disponible para reservar."),
        ("Staff member is not available for booking", "Ese profesional no está disponible para reservar."),
        ("Cannot create a booking in the past", "No se puede reservar en una fecha que ya pasó."),
        ("past date", "No se puede mover la cita a una fecha que ya pasó."),
        ("Only Pending bookings", "Solo se pueden cambiar las citas que siguen pendientes."),
        ("Only pending bookings can be confirmed", "Solo se pueden confirmar las citas pendientes."),
        ("must be confirmed", "Primero hay que confirmar la cita."),
        ("cannot be cancelled", "Una cita completada no se puede cancelar."),
        ("already cancelled", "Esa cita ya está cancelada."),
        ("Notes cannot exceed", "Las notas no pueden pasar de 500 caracteres."),
        ("End time must be later", "La hora de cierre tiene que ser posterior a la de apertura."),
        ("account has been deactivated", "Esta cuenta está desactivada. Pide al dueño que la reactive."),
        ("Invalid refresh token", "Tu sesión expiró. Vuelve a entrar."),
        ("Refresh token is expired", "Tu sesión expiró. Vuelve a entrar."),
        ("Invalid email or password", "El correo o la contraseña no son correctos."),
        ("Invalid credentials.", "Usuario o contraseña incorrectos."),
        ("was modified by another user", "Otra persona acaba de modificar este registro. Recarga la página e inténtalo de nuevo."),
        ("unexpected error", "Ocurrió un error inesperado. Inténtalo de nuevo.")
    ];
}
