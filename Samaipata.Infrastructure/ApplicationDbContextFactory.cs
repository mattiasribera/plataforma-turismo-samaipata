using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Infrastructure;

/// <summary>
/// Design-time factory for EF Core migrations tooling.
/// Uses ConnectionStrings__DefaultConnection env var or falls back to a local dev connection.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=SamaipataDB;Username=postgres;Password=admin";

        optionsBuilder.UseNpgsql(connectionString, o => o.UseNetTopologySuite());

        return new ApplicationDbContext(optionsBuilder.Options, AnonymousCurrentUser.Instance);
    }
}
