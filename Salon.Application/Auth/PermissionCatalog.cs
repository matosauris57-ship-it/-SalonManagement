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
        Mod("publicaciones", "Publicaciones", "Looks que envían las clientas. No salen en el sitio hasta aprobarlos.",
            Act("ver", "Ver"), Act("estado", "Aprobar o rechazar")),
        Mod("fidelidad", "Fidelidad", "Estrellitas de las clientas. El lavado gratis solo se entrega en recepción.",
            Act("canjear", "Canjear el regalo")),
        Mod("blogs", "Blog", "Artículos del sitio público: categorías, portada y comentarios.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar")),
        Mod("tienda", "Tienda", "Premios que se canjean con puntos y los pedidos pendientes de entrega.",
            Act("ver", "Ver"), Act("crear", "Crear"), Act("editar", "Editar"), Act("eliminar", "Eliminar"), Act("estado", "Entregar o cancelar")),
        Mod("ofertas", "Ofertas", "Promociones del salón. Al crear una se avisa por correo a los clientes.",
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
        Mod("correos", "Correos", "Plantillas de citas, cumpleaños y ofertas.",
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
        "publicaciones.ver", "publicaciones.estado",
        "fidelidad.canjear",
        "blogs.ver", "blogs.crear", "blogs.editar", "blogs.eliminar",
        "tienda.ver", "tienda.crear", "tienda.editar", "tienda.eliminar", "tienda.estado",
        "ofertas.ver", "ofertas.crear", "ofertas.editar", "ofertas.eliminar",
        "profesionales.ver",
        "servicios.ver", "servicios.crear",
        "planes.ver", "planes.crear",
        "productos.ver", "productos.editar",
        "horario.ver",
    ];

    /// <summary>Estilista: consulta la agenda. Si su perfil lo permite, ve la de todo el equipo.</summary>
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
