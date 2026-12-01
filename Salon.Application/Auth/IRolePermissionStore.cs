namespace Salon.Application.Auth;

public interface IRolePermissionStore
{
    IReadOnlyList<string> Get(string role);

    bool Allows(string? role, params string[] anyOf);

    void Save(string role, IReadOnlyCollection<string> permissions);

    void Reset(string role);
}
