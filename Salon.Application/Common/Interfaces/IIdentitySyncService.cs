using Salon.Domain.Entities;

namespace Salon.Application.Common.Interfaces;

/// <summary>
/// Keeps ASP.NET Core Identity users/roles in sync with domain User accounts.
/// </summary>
public interface IIdentitySyncService
{
    Task EnsureRolesAsync(CancellationToken cancellationToken = default);
    Task SyncUserAsync(User user, string? plainPassword = null, CancellationToken cancellationToken = default);
}
