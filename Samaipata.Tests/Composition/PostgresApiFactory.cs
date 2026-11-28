using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Samaipata.Infrastructure.Services;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Boots the real API composition root in the <c>Testing</c> environment against a real, throwaway PostgreSQL
/// (PostGIS) database, for queries EF InMemory cannot run (for example <c>EF.Functions.ILike</c>).
/// The connection string comes from <see cref="ConnectionStringVariable"/>; tests using this fixture are marked
/// with <see cref="PostgresFactAttribute"/> and are skipped when the variable is not set.
/// </summary>
/// <remarks>
/// In <c>Testing</c> the host drops and recreates the database on startup (EnsureDeleted/EnsureCreated + seed),
/// so the database name must start with <see cref="RequiredDatabasePrefix"/>. Example:
/// <c>docker run -d --rm --name samaipata-pg-test -e POSTGRES_PASSWORD=test -p 55432:5432 postgis/postgis:17-3.4-alpine</c>
/// and <c>SAMAIPATA_TEST_POSTGRES="Host=127.0.0.1;Port=55432;Database=samaipata_test;Username=postgres;Password=test"</c>.
/// </remarks>
public sealed class PostgresApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Environment variable holding the throwaway database connection string.</summary>
    public const string ConnectionStringVariable = "SAMAIPATA_TEST_POSTGRES";

    /// <summary>Safety guard: the host deletes this database on startup.</summary>
    public const string RequiredDatabasePrefix = "samaipata_test";

    // Test-only signing key (>= 32 bytes). Never used outside this fixture.
    private const string TestJwtKey = "samaipata-composition-tests-signing-key-0123456789";

    /// <summary>The configured connection string, or null when the variable is not set.</summary>
    public static string? ConnectionString => Environment.GetEnvironmentVariable(ConnectionStringVariable);

    public PostgresApiFactory()
    {
        Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "thumbs"));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = ConnectionString
            ?? throw new InvalidOperationException($"{ConnectionStringVariable} is not set.");
        var database = new NpgsqlConnectionStringBuilder(connectionString).Database ?? string.Empty;
        if (!database.StartsWith(RequiredDatabasePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Refusing to use database '{database}': the Testing host drops it on startup; its name must start with '{RequiredDatabasePrefix}'.");
        }

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:Key", TestJwtKey);
        // Issuer and audience come from the git-ignored appsettings.json otherwise; keep the tests self-contained.
        builder.UseSetting("Jwt:Issuer", "SamaipataTurismo");
        builder.UseSetting("Jwt:Audience", "SamaipataTurismo");
        builder.UseSetting("ALLOWED_ORIGINS", SamaipataApiFactory.AllowedOrigin);
        builder.UseSetting("DEV_AUTH_BYPASS", "false");
        builder.UseSetting("REDIS_CONNECTION_STRING", string.Empty);

        builder.ConfigureTestServices(services =>
        {
            RemoveHostedService<AbcSyncWorker>(services);
            RemoveHostedService<MigrateBogusReviewsService>(services);
        });
    }

    private static void RemoveHostedService<TService>(IServiceCollection services)
    {
        var descriptors = services
            .Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(TService))
            .ToList();
        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }
}

/// <summary>A fact that runs only when <see cref="PostgresApiFactory.ConnectionStringVariable"/> is set.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(PostgresApiFactory.ConnectionString))
        {
            Skip = $"Set {PostgresApiFactory.ConnectionStringVariable} to a throwaway PostGIS database to run this test.";
        }
    }
}

/// <summary>
/// Every class using <see cref="PostgresApiFactory"/> joins this collection: each host drops and recreates the same
/// throwaway database on startup, so those classes must not run in parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection
{
    /// <summary>Collection name.</summary>
    public const string Name = "Postgres";
}
