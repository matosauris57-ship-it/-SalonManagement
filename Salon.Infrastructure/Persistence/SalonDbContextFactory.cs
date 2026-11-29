using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Salon.Domain.Interfaces;

namespace Salon.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so <c>dotnet ef</c> can create <see cref="SalonDbContext"/>
/// without spinning up the full ASP.NET DI graph.
/// </summary>
public class SalonDbContextFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("SALON_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=SalonManagementDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

        var options = new DbContextOptionsBuilder<SalonDbContext>()
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
            .Options;

        return new SalonDbContext(options, new DesignTimeCurrentUserService());
    }

    private sealed class DesignTimeCurrentUserService : ICurrentUserService
    {
        public string UserEmail => "ef-design-time";
        public int UserId => 0;
    }
}
