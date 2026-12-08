using Microsoft.EntityFrameworkCore;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Persistence;

namespace Salon.API.Middleware;

/// <summary>
/// Picks the branch for this request from the X-Branch-Id header.
/// Unknown or inactive ids fall back to the first active branch.
/// </summary>
public class BranchContextMiddleware
{
    private readonly RequestDelegate _next;

    public BranchContextMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, SalonDbContext db, ICurrentBranch current)
    {
        var raw = context.Request.Headers["X-Branch-Id"].FirstOrDefault();
        _ = int.TryParse(raw, out var requested);

        var activeIds = await db.Branches.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.Id)
            .Select(b => b.Id)
            .ToListAsync();

        var chosen = activeIds.Contains(requested) ? requested : activeIds.FirstOrDefault();
        current.Use(chosen > 0 ? chosen : 1);
        await _next(context);
    }
}
