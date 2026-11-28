using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Services;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Boots the real API composition root (Program.cs) in-process, in the <c>Testing</c> environment,
/// without any external dependency: PostgreSQL is replaced by EF InMemory, background workers are removed
/// and health checks that probe the machine or the database are dropped so results stay deterministic.
/// </summary>
public sealed class SamaipataApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Origin accepted by the CORS policy in these tests.</summary>
    public const string AllowedOrigin = "https://allowed.samaipata.test";

    // Test-only signing key (>= 32 bytes). Never used outside this fixture.
    private const string TestJwtKey = "samaipata-composition-tests-signing-key-0123456789";

    // Points at a closed local port so nothing in the host can ever reach a real PostgreSQL instance
    // (the EF context is swapped for InMemory below; raw Npgsql probes fail fast instead).
    private const string UnreachableConnectionString =
        "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    private static readonly string[] NonDeterministicHealthChecks = ["postgresql", "processMemory", "diskStorage"];

    private readonly string _databaseName = $"samaipata-composition-{Guid.NewGuid()}";

    /// <summary>
    /// The final service collection, captured after Program.cs and the test overrides registered everything.
    /// Used by the composition tests to build a validating provider.
    /// </summary>
    public IServiceCollection? CapturedServices { get; private set; }

    public SamaipataApiFactory()
    {
        // Program.cs serves /uploads and /uploads/thumbs from the current directory; PhysicalFileProvider
        // requires both folders to exist before the host starts.
        Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "thumbs"));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", UnreachableConnectionString);
        builder.UseSetting("Jwt:Key", TestJwtKey);
        // Issuer and audience come from the git-ignored appsettings.json otherwise; keep the tests self-contained.
        builder.UseSetting("Jwt:Issuer", "SamaipataTurismo");
        builder.UseSetting("Jwt:Audience", "SamaipataTurismo");
        builder.UseSetting("ALLOWED_ORIGINS", AllowedOrigin);
        builder.UseSetting("DEV_AUTH_BYPASS", "false");
        builder.UseSetting("REDIS_CONNECTION_STRING", string.Empty);

        builder.ConfigureTestServices(services =>
        {
            ReplaceDatabaseWithInMemory(services);
            RemoveHostedService<AbcSyncWorker>(services);
            RemoveHostedService<MigrateBogusReviewsService>(services);

            services.Configure<HealthCheckServiceOptions>(options =>
            {
                foreach (var registration in options.Registrations
                             .Where(r => NonDeterministicHealthChecks.Contains(r.Name)).ToList())
                {
                    options.Registrations.Remove(registration);
                }
            });

            CapturedServices = services;
        });
    }

    private void ReplaceDatabaseWithInMemory(IServiceCollection services)
    {
        services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
        services.RemoveAll(typeof(DbContextOptions));
        services.RemoveAll(typeof(IDbContextFactory<ApplicationDbContext>));
        services.RemoveAll(typeof(ApplicationDbContext));

        var databaseName = _databaseName;
        services.AddDbContextFactory<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddScoped<ApplicationDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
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
