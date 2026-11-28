using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// POST /api/buscar/log over the real HTTP pipeline: the public web reports a finished search (result selected,
/// Enter, or a zero-result search left alone) and the API records it. Searches with results become one
/// <see cref="BusquedaRegistro"/> row, searches without results feed <see cref="BusquedaFallida"/>; the term is
/// normalized (trimmed, lowercased) like before.
/// </summary>
public sealed class SearchLogEndpointTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/buscar/log";

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public SearchLogEndpointTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_Anonymous_WithResults_Returns204_AndStoresOneNormalizedRecordedSearch()
    {
        var term = NewTerm();

        var response = await PostAsync(Body($"  {term.ToUpperInvariant()} ", 3));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var row = (await RecordedAsync(term)).Should().ContainSingle().Subject;
        row.TotalResultados.Should().Be(3);
        row.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        (await FailedAsync(term)).Should().BeEmpty();
    }

    [Fact]
    public async Task Post_WithResults_Twice_StoresOneRowPerLog()
    {
        var term = NewTerm();

        (await PostAsync(Body(term, 1))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(Body(term, 2))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await RecordedAsync(term)).Select(r => r.TotalResultados).Should().BeEquivalentTo(new[] { 1, 2 });
    }

    [Fact]
    public async Task Post_ZeroResults_Returns204_AndCountsTheFailedSearch()
    {
        var term = NewTerm();

        (await PostAsync(Body($" {term.ToUpperInvariant()}", 0))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(Body(term, 0))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var row = (await FailedAsync(term)).Should().ContainSingle().Subject;
        row.Conteo.Should().Be(2);
        (await RecordedAsync(term)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{"termino":"a","resultadosCount":1}""", "Termino")]
    [InlineData("""{"termino":"  b  ","resultadosCount":1}""", "Termino")]
    [InlineData("""{"termino":"   ","resultadosCount":1}""", "Termino")]
    [InlineData("""{"termino":"","resultadosCount":0}""", "Termino")]
    [InlineData("""{"resultadosCount":1}""", "Termino")]
    [InlineData("""{"termino":"cascada","resultadosCount":-1}""", "ResultadosCount")]
    [InlineData("""{"termino":"cascada"}""", "ResultadosCount")]
    public async Task Post_InvalidBody_Returns400ValidationProblem_AndStoresNothing(string json, string invalidField)
    {
        var before = await CountAllAsync();

        var response = await PostAsync(json);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.EnumerateObject().Select(p => p.Name).Should().Contain(invalidField);
        (await CountAllAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Post_TermLongerThan200AfterTrim_Returns400()
    {
        var response = await PostAsync(Body(new string('x', 201), 1));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors")
            .EnumerateObject().Select(p => p.Name).Should().Contain("Termino");
    }

    [Fact]
    public async Task Post_Exactly200AfterTrim_IsAccepted()
    {
        var term = $"zq{Guid.NewGuid():N}".PadRight(200, 'x');

        var response = await PostAsync(Body($"  {term}  ", 1));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await RecordedAsync(term)).Should().ContainSingle();
    }

    [Fact]
    public async Task Post_CountNotANumber_Returns400()
    {
        var response = await PostAsync("""{"termino":"cascada","resultadosCount":"many"}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Preflight_FromAllowedOrigin_AllowsJsonPost()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, Route);
        request.Headers.Add("Origin", SamaipataApiFactory.AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        var response = await _client.SendAsync(request);

        response.IsSuccessStatusCode.Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle(SamaipataApiFactory.AllowedOrigin);
        response.Headers.GetValues("Access-Control-Allow-Methods").Single().Should().Contain("POST");
        response.Headers.GetValues("Access-Control-Allow-Headers").Single().Should().ContainEquivalentOf("content-type");
    }

    [Fact]
    public async Task Preflight_FromOtherOrigin_IsNotAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, Route);
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTerm() => $"zq{Guid.NewGuid():N}"[..14];

    private static string Body(string termino, int resultadosCount) =>
        JsonSerializer.Serialize(new { termino, resultadosCount });

    private Task<HttpResponseMessage> PostAsync(string json) =>
        _client.PostAsync(Route, new StringContent(json, Encoding.UTF8, "application/json"));

    private async Task<List<BusquedaRegistro>> RecordedAsync(string termino)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.BusquedasRegistradas.AsNoTracking().Where(b => b.Termino == termino).ToListAsync();
    }

    private async Task<List<BusquedaFallida>> FailedAsync(string termino)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.BusquedasFallidas.AsNoTracking().Where(b => b.Termino == termino).ToListAsync();
    }

    private async Task<int> CountAllAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.BusquedasRegistradas.CountAsync() + await db.BusquedasFallidas.CountAsync();
    }
}
