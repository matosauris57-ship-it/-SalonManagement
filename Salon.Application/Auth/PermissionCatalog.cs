namespace Salon.Application.Auth;

/// <summary>
/// Modules and actions a role can be granted. Codes are stable: "modulo.accion".
/// </summary>
public static class PermissionCatalog
{
    public sealed record ActionDef(string Key, string Label);
    public sealed record ModuleDef(string Key, string Label, string Hint, ActionDef[] Actions);

    public static readonly ModuleDef[] Modules =
    [
        Mod("dashboard", "Dashboard", "Pantalla de inicio.",
            Act("ver", "Ver")),
        Mod("agenda", "Agenda", "Calendario de citas.",
            Act("ver", "Ver"), Act("estado", "Estado")),
        Mod("citas", "Citas", "Listado y alta de citas. Crear también deja ver clientes, profesionales y servicios.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("estado", "Estado"), Act("eliminar", "Eliminar")),
        Mod("clientes", "Clientes", "Ficha de clientes.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar")),
        Mod("profesionales", "Profesionales", "Equipo y su horario de trabajo.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar")),
        Mod("servicios", "Servicios", "Carta de servicios.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar")),
        Mod("planes", "Planes", "Paquetes con varios servicios y un precio propio.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar")),
        Mod("productos", "Productos", "Inventario del salón.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar")),
        Mod("ventas", "Ventas", "Cobros, reembolsos, anulaciones y la conciliación del día.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("estado", "Estado")),
        Mod("pagos", "Pagos al personal", "Comisiones y liquidaciones.",
            Act("ver", "Ver"), Act("editar", "Editar")),
        Mod("informes", "Informes", "Cifras del dashboard y la descarga del informe en PDF o Excel.",
            Act("ver", "Ver")),
        Mod("horario", "Horario del salón", "Días y horas de apertura.",
            Act("ver", "Ver"), Act("editar", "Editar")),
        Mod("cuentas", "Permisos y roles", "Cuentas del equipo y esta matriz.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("estado", "Estado"), Act("eliminar", "Eliminar")),
        Mod("sucursales", "Sucursales", "Locales del salón. Los clientes se comparten; el resto es de cada sucursal.",
            Act("ver", "Ver"), Act("editar", "Editar")),
        Mod("correos", "Correos", "Plantillas que se envían al guardar o confirmar una cita.",
            Act("ver", "Ver"), Act("editar", "Editar")),
    ];

    public static string Code(string module, string action) => $"{module}.{action}";

    public static IReadOnlyList<string> AllCodes { get; } =
        Modules.SelectMany(m => m.Actions.Select(a => Code(m.Key, a.Key))).ToList();

    private static readonly HashSet<string> Valid = new(AllCodes, StringComparer.Ordinal);

    public static bool IsValid(string code) => Valid.Contains(code);

    public static IReadOnlyList<string> ForRole(string role) => role switch
    {
        Roles.Owner => AllCodes,
        Roles.Reception => Reception,
        Roles.Staff => Staff,
        _ => Array.Empty<string>()
    };

    /// <summary>Same access reception has today, before anyone customises the matrix.</summary>
    public static readonly string[] Reception =
    [
        "dashboard.ver",
        "agenda.ver", "agenda.estado",
        "citas.ver", "citas.crear", "citas.editar", "citas.estado",
        "clientes.ver", "clientes.crear", "clientes.editar",
        "profesionales.ver",
        "servicios.ver", "servicios.crear",
        "planes.ver", "planes.crear",
        "productos.ver", "productos.editar",
        "horario.ver",
    ];

    /// <summary>Personal solo consulta su agenda y sus citas.</summary>
    public static readonly string[] Staff =
    [
        "dashboard.ver",
        "agenda.ver",
        "citas.ver",
    ];

    private static ModuleDef Mod(string key, string label, string hint, params ActionDef[] actions)
        => new(key, label, hint, actions);

    private static ActionDef Act(string key, string label) => new(key, label);
}
