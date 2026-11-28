using FluentAssertions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Samaipata.API.HealthChecks;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests;

public class AbcSyncHealthCheckTests
{
    private static readonly DateTime T0 = new(2026, 10, 11, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Evaluate_BeforeFirstAttempt_IsHealthy()
    {
        var result = AbcSyncHealthCheck.Evaluate(new AbcSyncStatus().GetSnapshot(), T0);

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public void Evaluate_FailingForLessThanThreshold_IsHealthy()
    {
        var status = new AbcSyncStatus();
        status.RecordFailure(T0, "ABC exige captcha (HTTP 403)");

        var result = AbcSyncHealthCheck.Evaluate(status.GetSnapshot(), T0.AddMinutes(90));

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public void Evaluate_NeverSucceededForMoreThanThreshold_IsDegradedWithReason()
    {
        var status = new AbcSyncStatus();
        status.RecordFailure(T0, "ABC exige captcha (HTTP 403)");

        var result = AbcSyncHealthCheck.Evaluate(status.GetSnapshot(), T0.AddHours(2).AddMinutes(1));

        result.Status.Should().Be(HealthStatus.Degraded);
        result.Description.Should().Contain("ABC exige captcha (HTTP 403)");
    }

    [Fact]
    public void Evaluate_LastSuccessOlderThanThreshold_IsDegraded()
    {
        var status = new AbcSyncStatus();
        status.RecordSuccess(T0);
        status.RecordFailure(T0.AddMinutes(15), "ABC respondió HTTP 500");

        var result = AbcSyncHealthCheck.Evaluate(status.GetSnapshot(), T0.AddHours(3));

        result.Status.Should().Be(HealthStatus.Degraded);
        result.Description.Should().Contain("ABC respondió HTTP 500");
    }

    [Fact]
    public void Evaluate_RecentSuccess_IsHealthy()
    {
        var status = new AbcSyncStatus();
        status.RecordSuccess(T0);

        var result = AbcSyncHealthCheck.Evaluate(status.GetSnapshot(), T0.AddMinutes(20));

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task CheckHealthAsync_NeverReportsUnhealthy()
    {
        var status = new AbcSyncStatus();
        status.RecordFailure(DateTime.UtcNow.AddDays(-3), "x");
        var check = new AbcSyncHealthCheck(status);

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.Should().Be(HealthStatus.Degraded);
    }
}
