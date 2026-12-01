using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Salon.Application.Auth;

namespace Salon.API.Authorization;

/// <summary>
/// Allows the request when the signed-in role has at least one of the given permission codes.
/// Owner always passes. Reads the live matrix, so a change applies without a new login.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _anyOf;

    public RequirePermissionAttribute(params string[] anyOf) => _anyOf = anyOf;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedObjectResult(new { error = "Tu sesión expiró. Vuelve a entrar." });
            return;
        }

        var role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var store = context.HttpContext.RequestServices.GetRequiredService<IRolePermissionStore>();
        if (store.Allows(role, _anyOf))
            return;

        context.Result = new ObjectResult(new { error = "No tienes permiso para esta acción." })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
    }
}
