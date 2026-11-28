using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Diagnostics;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    /// <summary>Name of the PostgreSQL check registered in <c>HealthCheckExtensions</c>.</summary>
    private const string DatabaseCheckName = "postgresql";

    private readonly HealthCheckService _healthCheckService;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        HealthCheckService healthCheckService,
        ILogger<HealthController> logger)
    {
        _healthCheckService = healthCheckService;
        _logger = logger;
    }

    public class SystemHealthResponse
    {
        public BackendHealth Backend { get; set; } = new();
        public DatabaseHealth Db { get; set; } = new();
        public string Status { get; set; } = "OK";
    }

    public class BackendHealth
    {
        public string Status { get; set; } = "OK";
        public double LatencyMs { get; set; }
        public string Version { get; set; } = "1.0.0";
    }

    public class DatabaseHealth
    {
        public string Status { get; set; } = "CONNECTED";
        public double LatencyMs { get; set; }
    }

    /// <summary>
    /// Health check simple con latencia del backend y DB.
    /// GET /api/v1/health
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetSystemHealth()
    {
        var response = new SystemHealthResponse();
        var swBackend = Stopwatch.StartNew();

        // 1. Medir latencia del backend (tiempo de respuesta de este endpoint)
        swBackend.Stop();
        response.Backend.LatencyMs = swBackend.Elapsed.TotalMilliseconds;

        // 2. PostgreSQL latency through the registered "postgresql" health check only.
        var swDb = Stopwatch.StartNew();
        var dbReport = await _healthCheckService.CheckHealthAsync(
            registration => registration.Name == DatabaseCheckName, HttpContext?.RequestAborted ?? default);
        swDb.Stop();
        response.Db.LatencyMs = swDb.Elapsed.TotalMilliseconds;

        // A missing registration counts as disconnected: nothing proves the database answers.
        if (!dbReport.Entries.TryGetValue(DatabaseCheckName, out var dbEntry))
        {
            response.Db.Status = "DISCONNECTED";
            _logger.LogWarning("Health check: the {Check} health check is not registered", DatabaseCheckName);
        }
        else if (dbEntry.Status == HealthStatus.Healthy)
        {
            response.Db.Status = "CONNECTED";
        }
        else
        {
            response.Db.Status = "DISCONNECTED";
            _logger.LogWarning(dbEntry.Exception, "Health check: DB no responde ({Status})", dbEntry.Status);
        }

        // 3. Determinar estado general
        if (response.Db.Status != "CONNECTED")
        {
            response.Status = "DEGRADED";
            return StatusCode(503, response);
        }

        response.Status = "OK";
        return Ok(response);
    }

    public class HealthCheckResult
    {
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = "Healthy";
        public double Duration { get; set; }
        public string? Exception { get; set; }
        public string? Description { get; set; }
        public double? UsagePercent { get; set; }
        public string? Unit { get; set; }
    }

    public class HealthReport
    {
        public string Status { get; set; } = "Healthy";
        public double TotalDuration { get; set; }
        public List<HealthCheckResult> Checks { get; set; } = new();
    }

    /// <summary>
    /// Detailed health with per-check exception text and host resource data.
    /// Restricted to SuperAdmin because it exposes infrastructure details.
    /// GET /api/v1/health/detailed
    /// </summary>
    [HttpGet("detailed")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> GetDetailedHealth()
    {
        var sw = Stopwatch.StartNew();

        var result = await _healthCheckService.CheckHealthAsync();
        sw.Stop();

        var checks = result.Entries.Select(e => MapToHealthCheckResult(e)).ToList();

        var globalStatus = DetermineOverallStatus(checks);

        var report = new HealthReport
        {
            Status = globalStatus,
            TotalDuration = sw.Elapsed.TotalMilliseconds,
            Checks = checks
        };

        if (globalStatus == "Unhealthy")
        {
            return StatusCode(503, report);
        }

        return Ok(report);
    }

    private HealthCheckResult MapToHealthCheckResult(KeyValuePair<string, Microsoft.Extensions.Diagnostics.HealthChecks.HealthReportEntry> entry)
    {
        double? usagePercent = null;
        string? unit = null;
        string? description = null;

        if (entry.Value.Data != null && entry.Value.Data.Count > 0)
        {
            if (entry.Value.Data.TryGetValue("memoryUsagePercent", out var memPercent) && memPercent != null)
            {
                usagePercent = Convert.ToDouble(memPercent);
                unit = "%";
            }
            else if (entry.Value.Data.TryGetValue("diskUsagePercent", out var diskPercent) && diskPercent != null)
            {
                usagePercent = Convert.ToDouble(diskPercent);
                unit = "%";
            }
            else if (entry.Value.Data.TryGetValue("processMemoryUsageMb", out var memMb) && memMb != null)
            {
                usagePercent = Convert.ToDouble(memMb);
                unit = "MB";
            }
            else if (entry.Value.Data.TryGetValue("allocatedMemory", out var allocMb) && allocMb != null)
            {
                usagePercent = Convert.ToDouble(allocMb);
                unit = "MB";
            }

            if (entry.Value.Data.TryGetValue("totalMemoryGb", out var totalGb) && totalGb != null)
            {
                description = $"Total: {totalGb:F1} GB";
            }
            else if (entry.Value.Data.TryGetValue("totalDiskSpaceGb", out var totalDiskGb) && totalDiskGb != null)
            {
                description = $"Total: {totalDiskGb:F1} GB";
            }
        }

        string statusName = entry.Value.Status switch
        {
            HealthStatus.Healthy => "Healthy",
            HealthStatus.Unhealthy => "Unhealthy",
            HealthStatus.Degraded => "Degraded",
            _ => "Unknown"
        };

        return new HealthCheckResult
        {
            Name = entry.Key,
            Status = statusName,
            Duration = entry.Value.Duration.TotalMilliseconds,
            Exception = entry.Value.Exception?.Message,
            Description = description ?? entry.Value.Description,
            UsagePercent = usagePercent,
            Unit = unit
        };
    }

    private string DetermineOverallStatus(List<HealthCheckResult> checks)
    {
        if (checks.Any(c => c.Status == "Unhealthy")) return "Unhealthy";
        if (checks.Any(c => c.Status == "Degraded")) return "Degraded";
        return "Healthy";
    }
}
