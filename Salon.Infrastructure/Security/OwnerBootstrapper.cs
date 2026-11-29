using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Salon.Application.Auth;
using Salon.Application.Common.Interfaces;
using Salon.Application.Security;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Security;

/// <summary>
/// Creates the first Owner account when the Users table is empty.
/// Credentials come only from configuration / environment / user-secrets —
/// never hardcoded defaults in source.
/// </summary>
public static class OwnerBootstrapper
{
    public static async Task EnsureOwnerAsync(
        SalonDbContext db,
        IPasswordHasher hasher,
        IIdentitySyncService identitySync,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (await db.DomainUsers.AnyAsync(cancellationToken))
            return;

        var enabled = configuration.GetValue("Seed:Enabled", defaultValue: false);
        if (!enabled)
        {
            logger.LogWarning(
                "No users in database and Seed:Enabled is false. " +
                "Set Seed:Enabled=true plus Seed:OwnerEmail / Seed:OwnerPassword " +
                "(user-secrets or environment variables) to bootstrap the first Owner.");
            return;
        }

        var email = configuration["Seed:OwnerEmail"]?.Trim();
        var password = configuration["Seed:OwnerPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogError(
                "Seed:Enabled is true but Seed:OwnerEmail / Seed:OwnerPassword are missing. " +
                "Bootstrap skipped — configure secrets before first run.");
            return;
        }

        if (!IsValidEmail(email))
        {
            logger.LogError("Seed:OwnerEmail is not a valid email address. Bootstrap skipped.");
            return;
        }

        if (!IsStrongPassword(password))
        {
            logger.LogError(
                "Seed:OwnerPassword does not meet policy " +
                "(min 12 chars, upper, lower, digit, special). Bootstrap skipped.");
            return;
        }

        if (!environment.IsDevelopment() && LooksLikePlaceholder(password))
        {
            logger.LogError("Seed:OwnerPassword looks like a placeholder. Bootstrap skipped in non-Development.");
            return;
        }

        var owner = new User(
            email: email,
            passwordHash: hasher.Hash(password),
            role: Roles.Owner,
            mustChangePassword: true);

        db.DomainUsers.Add(owner);
        await db.SaveChangesAsync(cancellationToken);
        await identitySync.SyncUserAsync(owner, password, cancellationToken);

        logger.LogInformation(
            "Bootstrapped first Owner account for {Email}. MustChangePassword=true.",
            owner.Email);
    }

    private static bool IsValidEmail(string email)
        => email.Contains('@')
           && email.IndexOf('@') > 0
           && email.IndexOf('@') < email.Length - 1
           && !email.Contains(' ');

    /// <summary>
    /// Strong password policy for bootstrap credentials.
    /// </summary>
    internal static bool IsStrongPassword(string password)
    {
        if (password.Length < 12) return false;
        if (!password.Any(char.IsUpper)) return false;
        if (!password.Any(char.IsLower)) return false;
        if (!password.Any(char.IsDigit)) return false;
        if (!password.Any(ch => !char.IsLetterOrDigit(ch))) return false;
        return true;
    }

    private static bool LooksLikePlaceholder(string password)
    {
        var lower = password.ToLowerInvariant();
        return lower.Contains("changeme")
               || lower.Contains("password")
               || lower.Contains("admin@123")
               || lower is "admin123" or "12345678";
    }
}
