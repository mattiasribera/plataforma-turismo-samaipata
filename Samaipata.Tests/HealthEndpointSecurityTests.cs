using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Samaipata.API.Controllers;
using Samaipata.API.Security;
using Xunit;

namespace Samaipata.Tests;

public class HealthEndpointSecurityTests
{
    [Fact]
    public void HealthController_IsNotAnonymousAtClassLevel()
    {
        // A class-level [AllowAnonymous] would override any action-level [Authorize].
        typeof(HealthController).GetCustomAttribute<AllowAnonymousAttribute>().Should().BeNull();
    }

    [Fact]
    public void GetSystemHealth_StaysAnonymous()
    {
        var method = typeof(HealthController).GetMethod(nameof(HealthController.GetSystemHealth))!;

        method.GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull();
    }

    [Fact]
    public void GetDetailedHealth_RequiresSuperAdmin()
    {
        var method = typeof(HealthController).GetMethod(nameof(HealthController.GetDetailedHealth))!;

        method.GetCustomAttribute<AllowAnonymousAttribute>().Should().BeNull();
        method.GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be("SuperAdminOnly");
    }

    private static HealthReport FailingReport() => new(
        new Dictionary<string, HealthReportEntry>
        {
            ["postgresql"] = new(
                HealthStatus.Unhealthy,
                description: "Connection refused to db:5432",
                duration: TimeSpan.FromMilliseconds(12),
                exception: new InvalidOperationException("Connection refused to db:5432"),
                data: new Dictionary<string, object> { ["host"] = "db" }),
            ["diskStorage"] = new(
                HealthStatus.Healthy,
                description: "Disk OK",
                duration: TimeSpan.FromMilliseconds(3),
                exception: null,
                data: null),
        },
        TimeSpan.FromMilliseconds(15));

    [Fact]
    public void PublicHealthResponse_OutsideDevelopment_ExposesOnlyNameStatusAndDuration()
    {
        var response = PublicHealthResponse.Create(FailingReport(), includeDetails: false);

        response.Status.Should().Be("Unhealthy");
        response.TotalDuration.Should().Be(15);
        var db = response.Checks.Single(c => c.Name == "postgresql");
        db.Status.Should().Be("Unhealthy");
        db.Duration.Should().Be(12);
        response.Checks.Should().AllSatisfy(c =>
        {
            c.Description.Should().BeNull();
            c.Exception.Should().BeNull();
            c.Data.Should().BeEmpty();
        });
    }

    [Fact]
    public void PublicHealthResponse_InDevelopment_KeepsDetails()
    {
        var response = PublicHealthResponse.Create(FailingReport(), includeDetails: true);

        var db = response.Checks.Single(c => c.Name == "postgresql");
        db.Exception.Should().Contain("Connection refused");
        db.Description.Should().Contain("Connection refused");
        db.Data.Should().ContainKey("host");
        response.Checks.Single(c => c.Name == "diskStorage").Description.Should().Be("Disk OK");
    }
}
