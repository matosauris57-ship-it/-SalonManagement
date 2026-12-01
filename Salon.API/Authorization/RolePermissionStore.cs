using System.Text.Json;
using Salon.Application.Auth;
using Salon.Domain.Common;

namespace Salon.API.Authorization;

/// <summary>
/// Role → permission codes. Defaults live in code; owner edits are stored in App_Data/role-permissions.json.
/// The Owner role is never stored: it always has every permission.
/// </summary>
public sealed class RolePermissionStore : IRolePermissionStore
{
    private static readonly string[] EditableRoles = [Roles.Reception, Roles.Staff];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _path;
    private readonly object _gate = new();
    private Dictionary<string, List<string>> _byRole;

    public RolePermissionStore(IHostEnvironment env)
    {
        var folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "role-permissions.json");
        _byRole = File.Exists(_path) ? ReadOrDefaults() : Defaults();
    }

    public IReadOnlyList<string> Get(string role)
    {
        if (role == Roles.Owner)
            return PermissionCatalog.AllCodes;

        lock (_gate)
        {
            if (_byRole.TryGetValue(role, out var list))
                return list;
        }

        return PermissionCatalog.ForRole(role);
    }

    public bool Allows(string? role, params string[] anyOf)
    {
        if (string.IsNullOrWhiteSpace(role) || anyOf.Length == 0)
            return false;

        if (role == Roles.Owner)
            return true;

        var owned = Get(role);
        return anyOf.Any(code => owned.Contains(code));
    }

    public void Save(string role, IReadOnlyCollection<string> permissions)
    {
        EnsureEditable(role);
        var clean = Normalize(permissions);

        lock (_gate)
        {
            _byRole[role] = clean;
            Persist();
        }
    }

    public void Reset(string role)
    {
        EnsureEditable(role);
        lock (_gate)
        {
            _byRole[role] = PermissionCatalog.ForRole(role).ToList();
            Persist();
        }
    }

    private static void EnsureEditable(string role)
    {
        if (role == Roles.Owner)
            throw new DomainException("El rol Dueño siempre tiene acceso total y no se puede recortar.");

        if (!EditableRoles.Contains(role))
            throw new DomainException("Ese rol no existe.");
    }

    private static List<string> Normalize(IReadOnlyCollection<string> permissions)
    {
        return permissions
            .Where(PermissionCatalog.IsValid)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();
    }

    private Dictionary<string, List<string>> Defaults() => new(StringComparer.Ordinal)
    {
        [Roles.Reception] = PermissionCatalog.Reception.ToList(),
        [Roles.Staff] = PermissionCatalog.Staff.ToList(),
    };

    private Dictionary<string, List<string>> ReadOrDefaults()
    {
        try
        {
            var json = File.ReadAllText(_path);
            var file = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json, JsonOptions);
            var next = Defaults();
            if (file is null)
                return next;

            foreach (var role in EditableRoles)
            {
                if (file.TryGetValue(role, out var list) && list is not null)
                    next[role] = Normalize(list);
            }

            return next;
        }
        catch
        {
            return Defaults();
        }
    }

    private void Persist()
    {
        var payload = EditableRoles.ToDictionary(role => role, role => _byRole[role]);
        File.WriteAllText(_path, JsonSerializer.Serialize(payload, JsonOptions));
    }
}
