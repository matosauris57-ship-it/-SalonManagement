using Microsoft.Extensions.Logging;

namespace Salon.Infrastructure.Persistence;

/// <summary>
/// Intentionally does <b>not</b> insert demo users, passwords, emails, or sample salon data.
/// All business data must come from the database via authenticated APIs after Owner bootstrap.
/// </summary>
public static class SalonSeeder
{
    /// <summary>
    /// No-op. Kept so call sites remain stable without shipping hardcoded seed data.
    /// </summary>
    public static Task SeedAsync(SalonDbContext context, ILogger? logger = null)
    {
        logger?.LogDebug(
            "SalonSeeder skipped: sample/demo data seeding is disabled for security. " +
            "Create staff, services, customers, and bookings through the API.");
        return Task.CompletedTask;
    }
}
