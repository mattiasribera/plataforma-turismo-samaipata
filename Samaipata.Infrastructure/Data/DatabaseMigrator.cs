using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Samaipata.Infrastructure.Data;

/// <summary>What startup should do with the database schema.</summary>
public enum MigrationAction
{
    /// <summary>Apply pending migrations (an empty or already baselined database).</summary>
    Migrate,

    /// <summary>The database has app tables but no migration history this assembly knows: refuse.</summary>
    FailLegacyDatabase,
}

/// <summary>
/// Applies EF Core migrations on startup and refuses to touch legacy databases
/// (created by <c>EnsureCreated</c> or the pre-baseline migration chain) until they are baselined
/// with <c>scripts/db/baseline-existing-db.sh</c>.
/// </summary>
public sealed class DatabaseMigrator
{
    /// <summary>A table every app database has; used to detect a non-empty database.</summary>
    public const string SentinelTable = "Atractivos";

    private readonly ApplicationDbContext _context;
    private readonly ILogger<DatabaseMigrator> _logger;

    /// <summary>Creates a migrator for the given context.</summary>
    /// <param name="context">The application database context.</param>
    /// <param name="logger">Logger for migration progress.</param>
    public DatabaseMigrator(ApplicationDbContext context, ILogger<DatabaseMigrator> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Returns whether migrations should run for a <c>RUN_MIGRATIONS</c> value.
    /// On by default; only an explicit "false" (case-insensitive) disables it.
    /// </summary>
    /// <param name="value">The raw configuration value, or null when unset.</param>
    /// <returns>True unless the value is "false".</returns>
    public static bool IsMigrationEnabled(string? value) =>
        !string.Equals(value?.Trim(), "false", StringComparison.OrdinalIgnoreCase);

    /// <summary>Decides whether migrating is safe for the observed database state.</summary>
    /// <param name="appTablesExist">Whether the app's tables already exist.</param>
    /// <param name="appliedMigrations">Rows in <c>__EFMigrationsHistory</c>.</param>
    /// <param name="knownMigrations">Migrations compiled into the current assembly.</param>
    /// <returns>The action to take.</returns>
    public static MigrationAction Decide(
        bool appTablesExist,
        IEnumerable<string> appliedMigrations,
        IEnumerable<string> knownMigrations)
    {
        if (!appTablesExist)
            return MigrationAction.Migrate;

        var known = knownMigrations.ToHashSet(StringComparer.Ordinal);
        return appliedMigrations.Any(known.Contains)
            ? MigrationAction.Migrate
            : MigrationAction.FailLegacyDatabase;
    }

    /// <summary>Waits until the database accepts connections.</summary>
    /// <param name="attempts">Maximum number of connection attempts.</param>
    /// <param name="delay">Delay between attempts.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">The database never became reachable.</exception>
    public async Task WaitForDatabaseAsync(int attempts, TimeSpan delay, CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                if (await _context.Database.CanConnectAsync(cancellationToken))
                    return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "Database connection attempt {Attempt} failed", attempt);
            }

            _logger.LogWarning("Database not reachable (attempt {Attempt}/{Attempts}); retrying", attempt, attempts);
            await Task.Delay(delay, cancellationToken);
        }

        throw new InvalidOperationException($"Could not connect to the database after {attempts} attempts.");
    }

    /// <summary>Applies pending migrations, refusing legacy databases.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">The database is a legacy database that must be baselined first.</exception>
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var appTablesExist = await TableExistsAsync(SentinelTable, cancellationToken);
        var applied = (await _context.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        var known = _context.Database.GetMigrations().ToList();

        if (Decide(appTablesExist, applied, known) == MigrationAction.FailLegacyDatabase)
        {
            throw new InvalidOperationException(
                $"The database already has app tables (\"{SentinelTable}\") but its __EFMigrationsHistory has none of the " +
                $"migrations this build knows ({string.Join(", ", known)}). It was created by EnsureCreated or the old " +
                "migration chain. Back it up, check its schema, then run scripts/db/baseline-existing-db.sh, " +
                "or set RUN_MIGRATIONS=false to start without migrating.");
        }

        var pending = known.Except(applied, StringComparer.Ordinal).ToList();
        if (pending.Count == 0)
        {
            _logger.LogInformation("Database schema is up to date ({Count} migrations applied)", applied.Count);
            return;
        }

        _logger.LogInformation("Applying {Count} pending migrations: {Migrations}", pending.Count, string.Join(", ", pending));
        await _context.Database.MigrateAsync(cancellationToken);
        _logger.LogInformation("Database migrations applied");
    }

    private async Task<bool> TableExistsAsync(string tableName, CancellationToken cancellationToken) =>
        await _context.Database
            .SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = {tableName}) AS \"Value\"")
            .SingleAsync(cancellationToken);
}
