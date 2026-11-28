using Microsoft.EntityFrameworkCore;
using Samaipata.API.Security;
using Samaipata.Application.Interfaces;
using Samaipata.Infrastructure;

namespace Samaipata.API.Composition;

/// <summary>PostgreSQL connection resolution and the EF Core context registrations.</summary>
public static class PersistenceExtensions
{
    /// <summary>
    /// Resolves the connection string (DefaultConnection in Development/Testing, DATABASE_URL first elsewhere),
    /// fails fast when none is configured, and registers the <see cref="ApplicationDbContext"/> factory plus a
    /// scoped context created from it.
    /// </summary>
    /// <exception cref="InvalidOperationException">No connection string is configured.</exception>
    public static WebApplicationBuilder AddSamaipataPersistence(this WebApplicationBuilder builder)
    {
        var connectionString = ResolveConnectionString(builder);

        // CreatedBy stamping. Singleton because the context factory is a singleton;
        // HttpCurrentUser reads the ambient request through IHttpContextAccessor.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<ICurrentUser, HttpCurrentUser>();

        // Postgres Database
        builder.Services.AddDbContextFactory<ApplicationDbContext>(options => {
            options.UseNpgsql(connectionString, o => o.UseNetTopologySuite());
        });

        builder.Services.AddScoped<ApplicationDbContext>(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

        return builder;
    }

    /// <summary>The connection string the API uses, for the database context and its health check alike.</summary>
    /// <exception cref="InvalidOperationException">No connection string is configured.</exception>
    public static string ResolveConnectionString(WebApplicationBuilder builder) =>
        ResolveConnectionString(
            builder.Configuration,
            builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"));

    /// <summary>
    /// DefaultConnection in Development/Testing; elsewhere DATABASE_URL (postgres:// URL) first, then DefaultConnection.
    /// </summary>
    /// <exception cref="InvalidOperationException">No connection string is configured.</exception>
    public static string ResolveConnectionString(IConfiguration configuration, bool isDevelopmentOrTesting)
    {
        string? connectionString = null;

        if (isDevelopmentOrTesting)
        {
            connectionString = configuration.GetConnectionString("DefaultConnection");
        }
        else
        {
            var databaseUrl = configuration["DATABASE_URL"];
            if (!string.IsNullOrEmpty(databaseUrl))
            {
                try
                {
                    connectionString = ConvertPostgresUrlToConnectionString(databaseUrl);
                }
                catch
                {
                    // Silently fall back — will be caught later if no connection string found
                }
            }

            if (string.IsNullOrEmpty(connectionString))
            {
                connectionString = configuration.GetConnectionString("DefaultConnection");
            }
        }

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                "No se encontró cadena de conexión. " +
                "Configure DATABASE_URL (producción) o ConnectionStrings:DefaultConnection (desarrollo).");
        }

        return connectionString;
    }

    // Helper: convertir URL postgres:// a cadena ADO.NET de Npgsql
    private static string ConvertPostgresUrlToConnectionString(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);

        var host = uri.Host;
        var port = uri.Port > 0 ? uri.Port : 5432;
        var database = uri.AbsolutePath.TrimStart('/');
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;

        return $"Host={host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true";
    }
}
