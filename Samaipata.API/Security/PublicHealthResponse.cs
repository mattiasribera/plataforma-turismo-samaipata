using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Samaipata.API.Security;

/// <summary>
/// Shapes the anonymous <c>/api/health</c> response. Outside Development only the overall status, the
/// total duration and each check's name, status and duration are exposed: descriptions, data and
/// exception text can reveal memory and disk figures, hosts, connection details or upstream errors.
/// The property names stay the same in every environment so consumers keep parsing the response.
/// </summary>
public static class PublicHealthResponse
{
    private static readonly IReadOnlyDictionary<string, object> NoData = new Dictionary<string, object>();

    /// <summary>One health check entry as exposed to anonymous callers.</summary>
    public sealed record Check(
        string Name,
        string Status,
        double Duration,
        string? Description,
        string? Exception,
        IReadOnlyDictionary<string, object> Data);

    /// <summary>The aggregate health report as exposed to anonymous callers.</summary>
    public sealed record Report(string Status, double TotalDuration, IReadOnlyList<Check> Checks);

    /// <summary>Builds the public response from a health report.</summary>
    /// <param name="report">The health check report.</param>
    /// <param name="includeDetails">True only in Development: adds description, data and exception text.</param>
    public static Report Create(HealthReport report, bool includeDetails)
    {
        ArgumentNullException.ThrowIfNull(report);

        var checks = report.Entries.Select(e => new Check(
            e.Key,
            e.Value.Status.ToString(),
            e.Value.Duration.TotalMilliseconds,
            includeDetails ? e.Value.Description : null,
            includeDetails ? e.Value.Exception?.Message : null,
            includeDetails ? e.Value.Data : NoData)).ToList();

        return new Report(report.Status.ToString(), report.TotalDuration.TotalMilliseconds, checks);
    }
}
