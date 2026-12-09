using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Salon.Infrastructure.Persistence;

namespace Salon.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public string OwnerEmail { get; } = $"owner.{Guid.NewGuid():N}@example.test";
    public string OwnerPassword { get; } = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

    private readonly string _jwtKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:Enabled"] = "true",
                ["Seed:OwnerEmail"] = OwnerEmail,
                ["Seed:OwnerPassword"] = OwnerPassword,
                ["Jwt:Key"] = _jwtKey,
                // Force a dummy connection string; DbContext is replaced below.
                ["ConnectionStrings:Default"] = "Server=(localdb)\\MSSQLLocalDB;Database=Unused;Trusted_Connection=True;",
                ["Spa:LaunchDevServer"] = "false",
                ["Spa:OpenBrowser"] = "false"
            });
        });

        // Must run before host Build so Program bootstrap uses InMemory.
        builder.ConfigureServices(services =>
        {
            ReplaceWithInMemory(services);
        });
    }

    private static void ReplaceWithInMemory(IServiceCollection services)
    {
        var remove = services
            .Where(d =>
                d.ServiceType == typeof(DbContextOptions<SalonDbContext>)
                || d.ServiceType == typeof(SalonDbContext)
                || d.ServiceType == typeof(DbContextOptions)
                || (d.ServiceType.IsGenericType
                    && d.ServiceType.GetGenericTypeDefinition() == typeof(IDbContextOptionsConfiguration<>)
                    && d.ServiceType.GenericTypeArguments[0] == typeof(SalonDbContext)))
            .ToList();

        foreach (var d in remove)
            services.Remove(d);

        // Drop leftover SQL Server provider services that conflict with InMemory.
        foreach (var d in services.Where(IsSqlServerEfService).ToList())
            services.Remove(d);

        services.AddDbContext<SalonDbContext>(options =>
            options.UseInMemoryDatabase("SalonIntegrationTests"));
    }

    private static bool IsSqlServerEfService(ServiceDescriptor d)
    {
        static bool MentionsSqlServer(string? s) =>
            !string.IsNullOrEmpty(s)
            && s.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
            && s.Contains("EntityFrameworkCore", StringComparison.OrdinalIgnoreCase);

        return MentionsSqlServer(d.ServiceType.FullName)
               || MentionsSqlServer(d.ImplementationType?.FullName)
               || MentionsSqlServer(d.ImplementationInstance?.GetType().FullName);
    }
}
