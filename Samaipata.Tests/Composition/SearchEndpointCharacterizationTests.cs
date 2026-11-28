using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes /api/buscar and /api/buscar/stats over the real HTTP pipeline (EF InMemory): request validation
/// (400 shapes and messages), the short-query shortcut, and the stats (top searches with results from
/// BusquedasRegistradas, top failed searches from BusquedasFallidas) with its EditorOrAbove policy.
/// The provider-specific search query (ILIKE) cannot run on InMemory; it is characterized against PostgreSQL in
/// <see cref="SearchPostgresCharacterizationTests"/>. Written against the pre-refactor controller; the expected
/// values must not change when the vertical moves to Application handlers.
/// </summary>
public sealed class SearchEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public SearchEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET /api/buscar: validation ──────────────────────────

    [Theory]
    [InlineData("/api/buscar")]
    [InlineData("/api/buscar?q=")]
    [InlineData("/api/buscar?q=%20%20")]
    public async Task Buscar_MissingOrBlankQ_Returns400ValidationProblem(string url)
    {
        // [ApiController] model binding turns an empty/blank value into null for the non-nullable 'q',
        // so the automatic ValidationProblemDetails answers before the controller's own message.
        var response = await _client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var root = await response.Content.ReadFromJsonAsync<JsonElement>();
        root.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("errors").GetProperty("q").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("The q field is required.");
    }

    [Fact]
    public async Task Buscar_QLongerThan200AfterTrim_Returns400Message()
    {
        var response = await _client.GetAsync($"/api/buscar?q={new string('x', 201)}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("{\"message\":\"El parámetro 'q' no puede exceder 200 caracteres.\"}");
    }

    [Fact]
    public async Task Buscar_LimitNotANumber_Returns400ValidationProblem()
    {
        var response = await _client.GetAsync("/api/buscar?q=ab&limit=abc");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var root = await response.Content.ReadFromJsonAsync<JsonElement>();
        root.GetProperty("errors").GetProperty("limit").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("The value 'abc' is not valid.");
    }

    [Theory]
    [InlineData("a")]
    [InlineData("%20b%20")]
    public async Task Buscar_QShorterThanTwoAfterTrim_ReturnsEmptyArray_WithoutQueryingOrRecording(string q)
    {
        var before = await CountRecordedSearchesAsync();

        var response = await _client.GetAsync($"/api/buscar?q={q}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await response.Content.ReadAsStringAsync()).Should().Be("[]");
        (await CountRecordedSearchesAsync()).Should().Be(before);
    }

    // ── GET /api/buscar/stats ────────────────────────────────

    [Fact]
    public async Task Stats_Anonymous_Returns401()
    {
        var response = await _client.GetAsync("/api/buscar/stats");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task Stats_BelowEditor_Returns403(UserRole role)
    {
        var response = await SendAsync("/api/buscar/stats", role);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(UserRole.Editor, "/api/buscar/stats")]
    [InlineData(UserRole.JefeTransito, "/api/buscar/stats?limit=3")]
    [InlineData(UserRole.SuperAdmin, "/api/buscar/stats?limit=-5")]
    public async Task Stats_EditorOrAbove_Returns200WithBothLists(UserRole role, string url)
    {
        var response = await SendAsync(url, role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        var root = await response.Content.ReadFromJsonAsync<JsonElement>();
        root.EnumerateObject().Select(p => p.Name).Should().Equal("topBusquedas", "topSinResultados");
        root.GetProperty("topBusquedas").ValueKind.Should().Be(JsonValueKind.Array);
        root.GetProperty("topSinResultados").ValueKind.Should().Be(JsonValueKind.Array);
    }

    [Fact]
    public async Task Stats_ReturnsTopTermsByCount_FromRecordedAndFailedSearches_RespectingLimit()
    {
        // Own host: the seeded rows must not leak into the other tests of this class.
        await using var factory = new SamaipataApiFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Samaipata.Infrastructure.ApplicationDbContext>();
            db.BusquedasRegistradas.AddRange(
                Recorded("cascada", 3), Recorded("cascada", 2), Recorded("cascada", 1),
                Recorded("fuerte", 4), Recorded("fuerte", 4),
                Recorded("mirador", 1),
                Recorded("borrado", 1, isDeleted: true), Recorded("borrado", 1, isDeleted: true),
                Recorded("borrado", 1, isDeleted: true), Recorded("borrado", 1, isDeleted: true));
            db.BusquedasFallidas.AddRange(
                new BusquedaFallida { Termino = "piscina", Conteo = 9 },
                new BusquedaFallida { Termino = "casino", Conteo = 5, Atendida = true },
                new BusquedaFallida { Termino = "karaoke", Conteo = 2 });
            await db.SaveChangesAsync();
        }

        var response = await SendAsync(factory, factory.CreateClient(), "/api/buscar/stats?limit=2", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(
            "{\"topBusquedas\":[{\"termino\":\"cascada\",\"totalBusquedas\":3},{\"termino\":\"fuerte\",\"totalBusquedas\":2}]," +
            "\"topSinResultados\":[{\"termino\":\"piscina\",\"totalBusquedas\":9},{\"termino\":\"casino\",\"totalBusquedas\":5}]}");
    }

    // ── helpers ──────────────────────────────────────────────

    private async Task<int> CountRecordedSearchesAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Samaipata.Infrastructure.ApplicationDbContext>();
        return await db.BusquedasFallidas.CountAsync() + await db.BusquedasRegistradas.CountAsync();
    }

    private static BusquedaRegistro Recorded(string termino, int totalResultados, bool isDeleted = false) =>
        new() { Termino = termino, TotalResultados = totalResultados, IsDeleted = isDeleted };

    private Task<HttpResponseMessage> SendAsync(string url, UserRole role) => SendAsync(_factory, _client, url, role);

    private static async Task<HttpResponseMessage> SendAsync(
        SamaipataApiFactory factory, HttpClient client, string url, UserRole role)
    {
        string token;
        using (var scope = factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(),
                Email = $"{role}@samaipata.test",
                Nombre = $"Test {role}",
                Rol = role,
                EsActivo = true,
            });
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
}
