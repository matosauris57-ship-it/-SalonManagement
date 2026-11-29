namespace Salon.Application.Auth;

/// <summary>
/// Named authorization policies used by the API.
/// </summary>
public static class AuthorizationPolicies
{
    public const string OwnerOnly = "OwnerOnly";
    public const string OwnerOrReception = "OwnerOrReception";
    public const string AuthenticatedStaff = "AuthenticatedStaff";
}
