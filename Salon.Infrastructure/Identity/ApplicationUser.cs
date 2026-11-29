using Microsoft.AspNetCore.Identity;

namespace Salon.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity user. Linked to the domain <c>User</c> via <see cref="DomainUserId"/>.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Primary key of the domain User entity (legacy salon account).</summary>
    public int DomainUserId { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>Active | Inactive</summary>
    public string Status { get; set; } = "Active";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAtUtc { get; set; }
}
