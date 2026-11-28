using Microsoft.EntityFrameworkCore;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Data;

namespace Samaipata.API.Composition;

/// <summary>Database schema creation/migration and seed data at startup.</summary>
public static class DatabaseInitializationExtensions
{
    /// <summary>
    /// Testing: waits for the database, recreates it and seeds test data (errors are logged).
    /// Other environments: waits for the database and applies migrations (fail fast unless
    /// <c>RUN_MIGRATIONS=false</c>), then runs the idempotent seeders (errors are logged).
    /// </summary>
    public static async Task InitializeSamaipataDatabaseAsync(this WebApplication app)
    {
        // Database schema and seed data
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<ApplicationDbContext>();
            var dbLogger = services.GetRequiredService<ILogger<Program>>();

            if (app.Environment.IsEnvironment("Testing"))
            {
                try
                {
                    // Retry loop para esperar a que PostgreSQL esté accesible
                    int retries = 0;
                    while (retries < 10)
                    {
                        try
                        {
                            await context.Database.CanConnectAsync();
                            break;
                        }
                        catch
                        {
                            retries++;
                            await Task.Delay(2000);
                        }
                    }
                    if (retries == 10)
                        throw new Exception("[DB] No se pudo conectar a PostgreSQL después de 10 intentos");

                    await context.Database.EnsureDeletedAsync();
                    await context.Database.EnsureCreatedAsync();
                    await Samaipata.Infrastructure.DatabaseSeeder.SeedAsync(context, seedTestUsers: true);
                }
                catch (Exception ex)
                {
                    dbLogger.LogError(ex, "Error al inicializar la BD.");
                }
            }
            else
            {
                // Fail fast: the API must not serve requests against an unknown schema.
                try
                {
                    var migrator = new DatabaseMigrator(context, services.GetRequiredService<ILogger<DatabaseMigrator>>());
                    await migrator.WaitForDatabaseAsync(attempts: 10, delay: TimeSpan.FromSeconds(3));

                    if (DatabaseMigrator.IsMigrationEnabled(app.Configuration["RUN_MIGRATIONS"]))
                        await migrator.MigrateAsync();
                    else
                        dbLogger.LogWarning("RUN_MIGRATIONS=false: skipping database migrations");
                }
                catch (Exception ex)
                {
                    dbLogger.LogCritical(ex, "Database migration failed; stopping startup.");
                    throw;
                }

                // Seed data is idempotent and best effort: a seeder bug is logged loudly but does not take the API down.
                try
                {
                    var demoMode = Samaipata.Infrastructure.DatabaseSeeder.IsDemoMode(app.Configuration["DEMO_MODE"]);
                    if (demoMode)
                        dbLogger.LogWarning("DEMO_MODE=true: seeding public demo accounts and invented content");
                    await Samaipata.Infrastructure.DatabaseSeeder.SeedAsync(
                        context,
                        seedTestUsers: demoMode || Samaipata.Infrastructure.DatabaseSeeder.ShouldSeedTestUsers(app.Environment.EnvironmentName));
                    if (demoMode)
                        await Samaipata.Infrastructure.DemoContentSeeder.SeedAsync(context);
                    else if (app.Environment.IsDevelopment())
                        await Samaipata.API.Data.SamaipataMassiveSeeder.SeedMassiveDataAsync(context, dbLogger);
                    dbLogger.LogInformation("Database seeders completed");
                }
                catch (Exception ex)
                {
                    dbLogger.LogError(ex, "Database seeding failed.");
                }
            }
        }
    }
}
