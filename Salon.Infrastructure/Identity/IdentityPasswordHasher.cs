using Microsoft.AspNetCore.Identity;
using Salon.Application.Security;

namespace Salon.Infrastructure.Identity;

/// <summary>
/// Adapts the application BCrypt hasher so Identity stores the same hash format
/// as the existing domain User table (no forced password resets).
/// </summary>
public class IdentityPasswordHasher : IPasswordHasher<ApplicationUser>
{
    private readonly IPasswordHasher _hasher;

    public IdentityPasswordHasher(IPasswordHasher hasher) => _hasher = hasher;

    public string HashPassword(ApplicationUser user, string password)
        => _hasher.Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(
        ApplicationUser user, string hashedPassword, string providedPassword)
        => _hasher.Verify(providedPassword, hashedPassword)
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
}
