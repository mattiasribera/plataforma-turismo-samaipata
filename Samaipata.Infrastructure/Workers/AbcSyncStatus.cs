using System.Net;
using System.Text.Json;

namespace Samaipata.Infrastructure.Workers;

/// <summary>
/// Immutable view of the ABC sync state at a point in time.
/// All timestamps are UTC; nulls mean "unknown" (no attempt since the process started).
/// </summary>
/// <param name="LastAttemptUtc">When the last sync attempt started.</param>
/// <param name="LastSuccessUtc">When the last successful sync attempt started.</param>
/// <param name="LastError">Short human-readable reason of the last failure; null after a success.</param>
/// <param name="ConsecutiveFailures">Number of failed attempts since the last success.</param>
/// <param name="NextAttemptUtc">When the next attempt is scheduled.</param>
/// <param name="FirstAttemptUtc">When the first attempt since startup started.</param>
public sealed record AbcSyncStatusSnapshot(
    DateTime? LastAttemptUtc,
    DateTime? LastSuccessUtc,
    string? LastError,
    int ConsecutiveFailures,
    DateTime? NextAttemptUtc,
    DateTime? FirstAttemptUtc)
{
    /// <summary>True when at least one attempt ran and the most recent one succeeded.</summary>
    public bool Available => LastAttemptUtc is not null && ConsecutiveFailures == 0;
}

/// <summary>
/// Thread-safe, in-memory record of the ABC sync worker state (registered as a singleton).
/// Deliberately not persisted: after a restart the state is unknown until the first attempt.
/// </summary>
public sealed class AbcSyncStatus
{
    private readonly object _gate = new();
    private DateTime? _lastAttemptUtc;
    private DateTime? _lastSuccessUtc;
    private DateTime? _firstAttemptUtc;
    private DateTime? _nextAttemptUtc;
    private string? _lastError;
    private int _consecutiveFailures;

    /// <summary>Number of failed attempts since the last success.</summary>
    public int ConsecutiveFailures
    {
        get { lock (_gate) return _consecutiveFailures; }
    }

    /// <summary>Records a successful attempt.</summary>
    /// <param name="attemptUtc">When the attempt started.</param>
    /// <returns>True when this success ends a streak of failures (recovery).</returns>
    public bool RecordSuccess(DateTime attemptUtc)
    {
        lock (_gate)
        {
            var recovered = _consecutiveFailures > 0;
            _firstAttemptUtc ??= attemptUtc;
            _lastAttemptUtc = attemptUtc;
            _lastSuccessUtc = attemptUtc;
            _lastError = null;
            _consecutiveFailures = 0;
            return recovered;
        }
    }

    /// <summary>Records a failed attempt.</summary>
    /// <param name="attemptUtc">When the attempt started.</param>
    /// <param name="reason">Short human-readable failure reason.</param>
    /// <returns>True when the reason differs from the previous state (first failure or new reason).</returns>
    public bool RecordFailure(DateTime attemptUtc, string reason)
    {
        lock (_gate)
        {
            var changed = _consecutiveFailures == 0 || !string.Equals(_lastError, reason, StringComparison.Ordinal);
            _firstAttemptUtc ??= attemptUtc;
            _lastAttemptUtc = attemptUtc;
            _lastError = reason;
            _consecutiveFailures = _consecutiveFailures == int.MaxValue ? int.MaxValue : _consecutiveFailures + 1;
            return changed;
        }
    }

    /// <summary>Records when the next attempt is scheduled.</summary>
    public void SetNextAttempt(DateTime nextAttemptUtc)
    {
        lock (_gate) _nextAttemptUtc = nextAttemptUtc;
    }

    /// <summary>Returns a consistent copy of the current state.</summary>
    public AbcSyncStatusSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new AbcSyncStatusSnapshot(
                _lastAttemptUtc, _lastSuccessUtc, _lastError, _consecutiveFailures, _nextAttemptUtc, _firstAttemptUtc);
        }
    }
}

/// <summary>Pure retry schedule for the ABC sync worker.</summary>
public static class AbcSyncBackoff
{
    /// <summary>Delay used with no failures.</summary>
    public static readonly TimeSpan BaseDelay = TimeSpan.FromMinutes(15);

    /// <summary>Upper bound for the delay.</summary>
    public static readonly TimeSpan MaxDelay = TimeSpan.FromHours(6);

    /// <summary>
    /// Returns the delay before the next attempt: 15 min doubled per consecutive failure, capped at 6 h.
    /// </summary>
    /// <param name="consecutiveFailures">Failures since the last success; negatives count as zero.</param>
    public static TimeSpan GetDelay(int consecutiveFailures)
    {
        if (consecutiveFailures <= 0)
            return BaseDelay;

        // 15 min * 2^5 already exceeds 6 h, so larger exponents are always capped.
        var exponent = Math.Min(consecutiveFailures, 10);
        var delay = TimeSpan.FromTicks(BaseDelay.Ticks * (1L << exponent));
        return delay > MaxDelay ? MaxDelay : delay;
    }
}

/// <summary>Raised when ABC answers with something other than usable data.</summary>
public sealed class AbcSyncException : Exception
{
    /// <summary>Creates the exception with a human-readable reason.</summary>
    public AbcSyncException(string reason, HttpStatusCode statusCode) : base(reason)
    {
        StatusCode = statusCode;
    }

    /// <summary>HTTP status returned by ABC.</summary>
    public HttpStatusCode StatusCode { get; }
}

/// <summary>Builds short, human-readable failure reasons for the ABC sync status.</summary>
public static class AbcSyncFailureReason
{
    /// <summary>
    /// True when the body is ABC's captcha gate (JSON "Complete el captcha" or the WAF "administrative rules" page).
    /// </summary>
    public static bool IsCaptchaChallenge(string? body) =>
        !string.IsNullOrEmpty(body) &&
        (body.Contains("captcha", StringComparison.OrdinalIgnoreCase) ||
         body.Contains("forbidden by administrative rules", StringComparison.OrdinalIgnoreCase));

    /// <summary>Describes a non-usable HTTP response.</summary>
    public static string FromResponse(HttpStatusCode statusCode, string? body) =>
        IsCaptchaChallenge(body)
            ? $"ABC exige captcha (HTTP {(int)statusCode})"
            : $"ABC respondió HTTP {(int)statusCode}";

    /// <summary>Describes an exception thrown during a sync attempt.</summary>
    public static string FromException(Exception ex) => ex switch
    {
        AbcSyncException abc => abc.Message,
        HttpRequestException { StatusCode: { } code } => $"ABC respondió HTTP {(int)code}",
        HttpRequestException => "No se pudo conectar con ABC",
        TaskCanceledException or TimeoutException => "Tiempo de espera agotado al consultar ABC",
        JsonException => "Respuesta de ABC con formato inesperado",
        _ => $"Error inesperado ({ex.GetType().Name})"
    };
}
