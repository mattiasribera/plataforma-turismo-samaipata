using System.Runtime.InteropServices;

namespace Samaipata.API.Composition;

/// <summary>Health checks behind <c>/api/health</c>.</summary>
public static class HealthCheckExtensions
{
    /// <summary>Registers the PostgreSQL, process memory, disk storage and ABC sync health checks.</summary>
    /// <exception cref="InvalidOperationException">No connection string is configured.</exception>
    public static WebApplicationBuilder AddSamaipataHealthChecks(this WebApplicationBuilder builder)
    {
        // Health Checks
        builder.Services.AddHealthChecks()
            // Same connection as the database context (DATABASE_URL in production), not a separate setting.
            .AddNpgSql(
                PersistenceExtensions.ResolveConnectionString(builder),
                name: "postgresql",
                tags: new[] { "database", "postgresql" })
            .AddProcessAllocatedMemoryHealthCheck(
                maximumMegabytesAllocated: 512,
                name: "processMemory",
                tags: new[] { "memory", "process" })
            .AddDiskStorageHealthCheck(
                setup: diskCheck => {
                    var rootPath = Path.GetPathRoot(Environment.CurrentDirectory) ?? "/";
                    var driveToCheck = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "C:\\" : rootPath;
                    diskCheck.AddDrive(driveToCheck, minimumFreeMegabytes: 1024);
                },
                name: "diskStorage",
                tags: new[] { "disk", "storage" })
            .AddCheck<Samaipata.API.HealthChecks.AbcSyncHealthCheck>(
                "abcSync",
                failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded,
                tags: new[] { "abc", "external" });

        return builder;
    }
}
