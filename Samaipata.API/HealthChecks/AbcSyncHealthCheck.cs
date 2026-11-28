using Microsoft.Extensions.Diagnostics.HealthChecks;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.API.HealthChecks;

/// <summary>
/// Reports the ABC sync as Degraded (never Unhealthy) when no sync has succeeded for longer than
/// <see cref="StaleThreshold"/> after at least one attempt. ABC is an external dependency, so its
/// outage must not mark the API itself as down.
/// </summary>
public sealed class AbcSyncHealthCheck(AbcSyncStatus status) : IHealthCheck
{
    /// <summary>Maximum time without a successful sync before reporting Degraded.</summary>
    public static readonly TimeSpan StaleThreshold = TimeSpan.FromHours(2);

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(Evaluate(status.GetSnapshot(), DateTime.UtcNow));

    /// <summary>Pure evaluation of a status snapshot at <paramref name="nowUtc"/>.</summary>
    public static HealthCheckResult Evaluate(AbcSyncStatusSnapshot snapshot, DateTime nowUtc)
    {
        var data = new Dictionary<string, object>
        {
            ["consecutiveFailures"] = snapshot.ConsecutiveFailures
        };
        if (snapshot.LastSuccessUtc is { } lastSuccess) data["lastSuccessUtc"] = lastSuccess;
        if (snapshot.LastAttemptUtc is { } lastAttempt) data["lastAttemptUtc"] = lastAttempt;
        if (snapshot.LastError is { } lastError) data["lastError"] = lastError;

        if (snapshot.LastAttemptUtc is null)
            return HealthCheckResult.Healthy("Sincronización con ABC sin intentos todavía", data);

        var staleSince = snapshot.LastSuccessUtc ?? snapshot.FirstAttemptUtc ?? snapshot.LastAttemptUtc.Value;
        if (nowUtc - staleSince > StaleThreshold)
        {
            var since = snapshot.LastSuccessUtc is null
                ? "sin sincronizaciones exitosas desde el inicio"
                : $"última sincronización exitosa {staleSince:yyyy-MM-dd HH:mm} UTC";
            return HealthCheckResult.Degraded(
                $"Sincronización con ABC no disponible ({since}): {snapshot.LastError ?? "motivo desconocido"}",
                data: data);
        }

        return HealthCheckResult.Healthy(
            snapshot.ConsecutiveFailures == 0
                ? "Sincronización con ABC operativa"
                : $"Sincronización con ABC fallando recientemente: {snapshot.LastError}",
            data);
    }
}
