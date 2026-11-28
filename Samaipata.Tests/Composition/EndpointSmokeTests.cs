using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace Samaipata.Tests.Composition;

/// <summary>
/// In-process smoke tests over the real HTTP pipeline built by Program.cs: routing, anonymous access,
/// authorization policies, security headers, CORS and rate limiting. They pin the behavior that a
/// refactor of the composition root must preserve.
/// </summary>
public sealed class EndpointSmokeTests : IClassFixture<SamaipataApiFactory>
{
    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public EndpointSmokeTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_IsAnonymousAndHealthy()
    {
        var response = await _client.GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain("status");
    }

    [Fact]
    public async Task HealthEndpoint_OutsideDevelopment_HidesCheckDescriptionAndData()
    {
        // The host runs in "Testing"; the remaining abcSync check reports a description and data
        // (failure counters, last error) that anonymous callers must not see.
        var response = await _client.GetAsync("/api/health");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var checks = json.RootElement.GetProperty("checks").EnumerateArray().ToList();
        checks.Should().NotBeEmpty();
        foreach (var check in checks)
        {
            check.GetProperty("name").GetString().Should().NotBeNullOrEmpty();
            check.GetProperty("status").GetString().Should().NotBeNullOrEmpty();
            check.GetProperty("duration").ValueKind.Should().Be(JsonValueKind.Number);
            check.GetProperty("description").ValueKind.Should().Be(JsonValueKind.Null);
            check.GetProperty("exception").ValueKind.Should().Be(JsonValueKind.Null);
            check.GetProperty("data").EnumerateObject().Should().BeEmpty();
        }
    }

    [Fact]
    public async Task SystemHealth_IsAnonymous_AndReportsMissingDatabaseCheckAs503()
    {
        // The fixture removes the "postgresql" health check, so the controller has no database probe to rely on.
        var response = await _client.GetAsync("/api/v1/health");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadAsStringAsync()).Should().Contain("DISCONNECTED");
    }

    [Theory]
    [InlineData("/api/categorias")]
    [InlineData("/api/atractivos")]
    [InlineData("/api/servicios")]
    [InlineData("/api/ubicaciones")]
    [InlineData("/api/DatosUtiles")]
    [InlineData("/api/alertas")]
    [InlineData("/api/v1/noticias")]
    [InlineData("/api/v1/incidentes")]
    [InlineData("/api/v1/config")]
    [InlineData("/api/carretera")]
    [InlineData("/api/v1/carretera/estado")]
    [InlineData("/api/v1/ruta-rn7")]
    public async Task AnonymousGet_ReturnsOk(string url)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK, $"GET {url} is public");
    }

    [Theory]
    [InlineData("GET", "/api/busquedas-fallidas")] // ViewerOrAbove (class level)
    [InlineData("GET", "/api/Dashboard/stats")] // ViewerOrAbove
    [InlineData("GET", "/api/resenas")] // ViewerOrAbove (action level)
    [InlineData("PATCH", "/api/resenas/00000000-0000-0000-0000-000000000001")] // ModeradorOrAbove
    [InlineData("GET", "/api/contactos")] // EditorOrAbove
    [InlineData("GET", "/api/admin/noticias")] // EditorOrAbove
    [InlineData("GET", "/api/usuarios")] // SuperAdminOnly (class level)
    [InlineData("GET", "/api/auditoria/actividad")] // SuperAdminOnly
    [InlineData("GET", "/api/v1/health/detailed")] // SuperAdminOnly (action level)
    [InlineData("GET", "/api/v1/ruta-rn7/A/revisions")] // RoadAdmin
    [InlineData("POST", "/api/auth/change-password")] // [Authorize] without policy
    [InlineData("GET", "/metrics")] // Prometheus scrape endpoint, SuperAdminOnly
    public async Task ProtectedEndpoint_WithoutToken_Returns401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, $"{method} {url} requires authentication");
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent_OnPublicAndRejectedResponses()
    {
        foreach (var url in new[] { "/api/health", "/api/usuarios" })
        {
            var response = await _client.GetAsync(url);

            response.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");
            response.Headers.GetValues("X-Frame-Options").Should().ContainSingle("DENY");
            response.Headers.GetValues("Referrer-Policy").Should().ContainSingle("strict-origin-when-cross-origin");
            response.Headers.GetValues("X-XSS-Protection").Should().ContainSingle("1; mode=block");
        }
    }

    [Fact]
    public async Task CorsPreflight_FromAllowedOrigin_IsAcceptedBeforeAuthorization()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/usuarios");
        request.Headers.Add("Origin", SamaipataApiFactory.AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle(SamaipataApiFactory.AllowedOrigin);
        response.Headers.GetValues("Access-Control-Allow-Credentials").Should().ContainSingle("true");
    }

    [Fact]
    public async Task Cors_FromUnknownOrigin_IsNotAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/categorias");
        request.Headers.Add("Origin", "https://evil.example");

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task DevAuthBypass_IsOffInTesting()
    {
        // With the bypass on, anonymous requests would run as SuperAdmin and get 200 here.
        var response = await _client.GetAsync("/api/admin/stats");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LoginEndpoint_IsRateLimited_AfterFiveRequestsPerMinute()
    {
        // A dedicated host so the per-IP LoginLimit window does not leak into other tests.
        using var factory = new SamaipataApiFactory();
        using var client = factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
        {
            using var content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            var response = await client.PostAsync("/api/auth/login", content);
            statuses.Add(response.StatusCode);
        }

        statuses.Take(5).Should().NotContain(HttpStatusCode.TooManyRequests);
        statuses[5].Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task UnknownRoute_Returns404()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
