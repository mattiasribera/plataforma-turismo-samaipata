using Xunit;
using System.Net;

namespace Samaipata.Tests;

/// <summary>
/// Tests básicos de endpoints que se pueden ejecutar contra
/// el servidor de desarrollo local. NO requieren WebApplicationFactory.
/// </summary>
[Trait("Category", "LiveServer")]
public class CarreteraEndpointTests
{
    private const string BaseUrl = "http://localhost:50629";

    [Fact]
    public async Task HealthEndpoint_Returns200()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("status", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetCarretera_Returns200()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/api/carretera");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.NotNull(content);
    }

    [Fact]
    public async Task GetCarreteraSummary_Returns200Or404()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/api/v1/carretera/summary");

        // Puede ser 200 OK o 404 si no hay datos, pero NUNCA 401
        Assert.True(
            response.StatusCode == HttpStatusCode.OK ||
            response.StatusCode == HttpStatusCode.NotFound,
            $"Expected 200 or 404, got {response.StatusCode}");
    }

    [Fact]
    public async Task CarreteraHub_NegotiateEndpoint_Exists()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/hubs/carretera/negotiate?negotiateVersion=1");

        // Puede ser 200, 400, o 401 pero NUNCA 404
        Assert.True(
            response.StatusCode != HttpStatusCode.NotFound,
            $"CarreteraHub negotiate endpoint should exist. Got {response.StatusCode}");
    }

    [Fact]
    public async Task LiveHub_NegotiateEndpoint_Exists()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/hubs/live/negotiate?negotiateVersion=1");

        // Puede ser 200, 400, o 401 pero NUNCA 404
        Assert.True(
            response.StatusCode != HttpStatusCode.NotFound,
            $"LiveHub negotiate endpoint should exist. Got {response.StatusCode}");
    }

    [Fact]
    public async Task GetAtractivos_Returns200()
    {
        using var client = new HttpClient();
        var response = await client.GetAsync($"{BaseUrl}/api/atractivos");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("items", content);
    }

    [Fact]
    public async Task GetResenas_Returns200()
    {
        // First get an atractivo ID
        using var client = new HttpClient();
        var atractivosResp = await client.GetAsync($"{BaseUrl}/api/atractivos");
        atractivosResp.EnsureSuccessStatusCode();
        var atractivosJson = await atractivosResp.Content.ReadAsStringAsync();

        var atractivoId = atractivosJson.Split("\"id\":\"")[1].Split('\"')[0];

        var response = await client.GetAsync($"{BaseUrl}/api/atractivos/{atractivoId}/resenas?page=1&pageSize=6");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("items", content);
    }
}
