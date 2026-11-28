using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Samaipata.API.Controllers;
using Xunit;

namespace Samaipata.Tests;

public class HealthControllerTests
{
    private static HealthCheckService BuildHealthCheckService(HealthCheckResult postgresql)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks()
            .AddCheck("postgresql", () => postgresql)
            // Unrelated checks must not influence the database status reported by GetSystemHealth.
            .AddCheck("diskStorage", () => HealthCheckResult.Unhealthy("disk full"));
        return services.BuildServiceProvider().GetRequiredService<HealthCheckService>();
    }

    private static HealthController CreateController(HealthCheckResult postgresql) => new(
        BuildHealthCheckService(postgresql),
        NullLogger<HealthController>.Instance);

    [Fact]
    public async Task GetSystemHealth_HealthyPostgresqlCheck_ReturnsOkConnected()
    {
        var result = await CreateController(HealthCheckResult.Healthy()).GetSystemHealth();

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var body = ok.Value.Should().BeOfType<HealthController.SystemHealthResponse>().Subject;
        body.Status.Should().Be("OK");
        body.Db.Status.Should().Be("CONNECTED");
        body.Db.LatencyMs.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task GetSystemHealth_UnhealthyPostgresqlCheck_Returns503Disconnected()
    {
        var result = await CreateController(HealthCheckResult.Unhealthy("down")).GetSystemHealth();

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(503);
        var body = objectResult.Value.Should().BeOfType<HealthController.SystemHealthResponse>().Subject;
        body.Status.Should().Be("DEGRADED");
        body.Db.Status.Should().Be("DISCONNECTED");
    }
}
