using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes every /api/busquedas-fallidas route over the real HTTP pipeline (status codes, JSON shape,
/// filters, ordering, aggregation and authorization) plus the failed-search recorder that the public search
/// uses. Written against the pre-refactor controller; the expected values must not change when the vertical
/// moves to Application handlers.
/// </summary>
public sealed class BusquedasFallidasEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] ItemProperties =
        ["id", "termino", "sessionId", "conteo", "atendida", "fechaAtencion", "notasAdmin", "createdAt"];
    private static readonly string[] PageProperties = ["items", "metadata"];
    private static readonly string[] MetadataProperties =
        ["totalCount", "pageSize", "currentPage", "totalPages", "hasNext", "hasPrevious"];
    private static readonly string[] ResumenProperties =
        ["termino", "conteoTotal", "primeraBusqueda", "ultimaBusqueda", "atendida"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public BusquedasFallidasEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── authorization (ViewerOrAbove reads, EditorOrAbove atender) ──

    [Theory]
    [InlineData("GET", "/api/busquedas-fallidas")]
    [InlineData("GET", "/api/busquedas-fallidas/top")]
    [InlineData("PUT", "/api/busquedas-fallidas/00000000-0000-0000-0000-000000000001/atender")]
    public async Task Anonymous_Returns401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Get_AnyRole_Returns200(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/busquedas-fallidas", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
    }

    // ── GET /api/busquedas-fallidas ──────────────────────────

    [Fact]
    public async Task Get_ReturnsPagedShape_OrderedByConteoThenNewest()
    {
        var tag = NewTag();
        var now = DateTime.UtcNow;
        await SeedAsync(
            Busqueda($"{tag} uno", conteo: 2, createdAt: now.AddMinutes(-3)),
            Busqueda($"{tag} dos", conteo: 5, createdAt: now.AddMinutes(-2), sessionId: "s1"),
            Busqueda($"{tag} tres", conteo: 2, createdAt: now.AddMinutes(-1)),
            Busqueda($"{tag} cuatro", conteo: 1, createdAt: now, atendida: true, notas: "listo"));

        var root = await GetJsonAsync($"/api/busquedas-fallidas?search={tag}");

        PropertyNames(root).Should().Equal(PageProperties);
        var metadata = root.GetProperty("metadata");
        PropertyNames(metadata).Should().Equal(MetadataProperties);
        metadata.GetProperty("totalCount").GetInt32().Should().Be(4);
        metadata.GetProperty("pageSize").GetInt32().Should().Be(20);
        metadata.GetProperty("currentPage").GetInt32().Should().Be(1);
        Terminos(root).Should().Equal($"{tag} dos", $"{tag} tres", $"{tag} uno", $"{tag} cuatro");

        var items = root.GetProperty("items").EnumerateArray().ToList();
        foreach (var item in items) PropertyNames(item).Should().Equal(ItemProperties);
        items[0].GetProperty("sessionId").GetString().Should().Be("s1");
        items[0].GetProperty("conteo").GetInt32().Should().Be(5);
        items[0].GetProperty("fechaAtencion").ValueKind.Should().Be(JsonValueKind.Null);
        items[3].GetProperty("atendida").GetBoolean().Should().BeTrue();
        items[3].GetProperty("notasAdmin").GetString().Should().Be("listo");
        items[3].GetProperty("fechaAtencion").ValueKind.Should().Be(JsonValueKind.String);
    }

    [Theory]
    [InlineData("atendidas=true", new[] { "b" })]
    [InlineData("atendidas=false", new[] { "a" })]
    [InlineData("", new[] { "a", "b" })]
    public async Task Get_FiltersByAtendidas(string filter, string[] expectedSuffixes)
    {
        var tag = NewTag();
        await SeedAsync(Busqueda($"{tag} a", conteo: 2), Busqueda($"{tag} b", conteo: 1, atendida: true));

        var root = await GetJsonAsync($"/api/busquedas-fallidas?search={tag}&{filter}");

        Terminos(root).Should().Equal(expectedSuffixes.Select(s => $"{tag} {s}"));
    }

    [Fact]
    public async Task Get_Search_IsCaseInsensitive()
    {
        var tag = NewTag();
        await SeedAsync(Busqueda($"{tag} lower", conteo: 2), Busqueda($"{tag.ToUpperInvariant()} UPPER", conteo: 1));

        var root = await GetJsonAsync($"/api/busquedas-fallidas?search={tag.ToUpperInvariant()}");

        Terminos(root).Should().Equal($"{tag} lower", $"{tag.ToUpperInvariant()} UPPER");
    }

    [Fact]
    public async Task Get_Paginates_AndClampsPageSizeTo50()
    {
        var tag = NewTag();
        await SeedAsync(Enumerable.Range(0, 5).Select(i => Busqueda($"{tag} {i}", conteo: 10 - i)).ToArray());

        var page = await GetJsonAsync($"/api/busquedas-fallidas?search={tag}&page=2&pageSize=2");
        Terminos(page).Should().Equal($"{tag} 2", $"{tag} 3");
        page.GetProperty("metadata").GetProperty("totalPages").GetInt32().Should().Be(3);

        var big = await GetJsonAsync($"/api/busquedas-fallidas?search={tag}&pageSize=1000");
        big.GetProperty("metadata").GetProperty("pageSize").GetInt32().Should().Be(50);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-3, -1)]
    public async Task Get_PageAndPageSizeBelowOne_AreRaisedToOne(int page, int pageSize)
    {
        var tag = NewTag();
        await SeedAsync(Busqueda($"{tag} a", conteo: 2), Busqueda($"{tag} b", conteo: 1));

        var root = await GetJsonAsync($"/api/busquedas-fallidas?search={tag}&page={page}&pageSize={pageSize}");

        Terminos(root).Should().Equal($"{tag} a");
        var metadata = root.GetProperty("metadata");
        metadata.GetProperty("pageSize").GetInt32().Should().Be(1);
        metadata.GetProperty("currentPage").GetInt32().Should().Be(1);
        metadata.GetProperty("totalPages").GetInt32().Should().Be(2);
    }

    [Fact]
    public async Task Get_InvalidAtendidas_Returns400()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/busquedas-fallidas?atendidas=quizas", UserRole.Viewer);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── GET /api/busquedas-fallidas/top ──────────────────────

    [Fact]
    public async Task Top_AggregatesPendingByTermino_OrderedByTotal()
    {
        var tag = NewTag();
        var t0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await SeedAsync(
            Busqueda($"{tag} a", conteo: 1_000_000, createdAt: t0),
            Busqueda($"{tag} a", conteo: 5, createdAt: t0.AddDays(2)),
            Busqueda($"{tag} b", conteo: 1_000_002, createdAt: t0.AddDays(1)),
            Busqueda($"{tag} atendida", conteo: 9_999_999, createdAt: t0, atendida: true));

        var response = await SendAsync(HttpMethod.Get, "/api/busquedas-fallidas/top?cantidad=2", UserRole.Viewer);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = json.RootElement.EnumerateArray().ToList();
        items.Should().HaveCount(2);
        foreach (var item in items) PropertyNames(item).Should().Equal(ResumenProperties);
        items[0].GetProperty("termino").GetString().Should().Be($"{tag} a");
        items[0].GetProperty("conteoTotal").GetInt32().Should().Be(1_000_005);
        items[0].GetProperty("primeraBusqueda").GetDateTime().ToUniversalTime().Should().Be(t0);
        items[0].GetProperty("ultimaBusqueda").GetDateTime().ToUniversalTime().Should().Be(t0.AddDays(2));
        items[0].GetProperty("atendida").GetBoolean().Should().BeFalse();
        items[1].GetProperty("termino").GetString().Should().Be($"{tag} b");
    }

    [Theory]
    [InlineData("", 10)]
    [InlineData("?cantidad=0", 0)]
    [InlineData("?cantidad=-1", 0)]
    public async Task Top_LimitsToCantidad(string query, int max)
    {
        await SeedAsync(Enumerable.Range(0, 12).Select(i => Busqueda($"{NewTag()} {i}", conteo: 1)).ToArray());

        var response = await SendAsync(HttpMethod.Get, $"/api/busquedas-fallidas/top{query}", UserRole.Viewer);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<JsonElement>>();
        items!.Count.Should().Be(max);
    }

    // ── PUT /api/busquedas-fallidas/{id}/atender ─────────────

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task Atender_BelowEditor_Returns403_AndLeavesItPending(UserRole role)
    {
        var busqueda = Busqueda($"{NewTag()} x", conteo: 1);
        await SeedAsync(busqueda);

        var response = await SendAsync(HttpMethod.Put, $"/api/busquedas-fallidas/{busqueda.Id}/atender", role, "\"agregado\"");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAsync(busqueda.Id)).Atendida.Should().BeFalse();
    }

    [Fact]
    public async Task Atender_Editor_Returns204_AndStoresNotas()
    {
        var busqueda = Busqueda($"{NewTag()} x", conteo: 1);
        await SeedAsync(busqueda);

        var response = await SendAsync(HttpMethod.Put, $"/api/busquedas-fallidas/{busqueda.Id}/atender", UserRole.Editor, "\"agregado\"");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        var saved = await LoadAsync(busqueda.Id);
        saved.Atendida.Should().BeTrue();
        saved.FechaAtencion.Should().NotBeNull();
        saved.NotasAdmin.Should().Be("agregado");
        saved.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Atender_JsonNull_ClearsNotas()
    {
        var busqueda = Busqueda($"{NewTag()} x", conteo: 1, notas: "previa");
        await SeedAsync(busqueda);

        var response = await SendAsync(HttpMethod.Put, $"/api/busquedas-fallidas/{busqueda.Id}/atender", UserRole.Editor, "null");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await LoadAsync(busqueda.Id);
        saved.Atendida.Should().BeTrue();
        saved.NotasAdmin.Should().BeNull();
    }

    [Fact]
    public async Task Atender_ObjectBody_Returns400()
    {
        var response = await SendAsync(HttpMethod.Put, $"/api/busquedas-fallidas/{Guid.NewGuid()}/atender", UserRole.Editor, """{"notasAdmin":"x"}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Atender_Missing_Returns404()
    {
        var response = await SendAsync(HttpMethod.Put, $"/api/busquedas-fallidas/{Guid.NewGuid()}/atender", UserRole.Editor, "\"n\"");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── failed-search recorder (used by the public search) ───

    [Fact]
    public async Task Recorder_NormalizesTerm_AndIncrementsExisting()
    {
        var tag = NewTag();
        using (var scope = _factory.Services.CreateScope())
        {
            var recorder = scope.ServiceProvider.GetRequiredService<IBusquedaFallidaService>();
            await recorder.RegistrarBusquedaAsync($"  {tag.ToUpperInvariant()} Hotel ", "sess-1");
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var recorder = scope.ServiceProvider.GetRequiredService<IBusquedaFallidaService>();
            await recorder.RegistrarBusquedaAsync($"{tag} hotel", "sess-2");
        }

        using var read = _factory.Services.CreateScope();
        var rows = await read.ServiceProvider.GetRequiredService<ApplicationDbContext>().BusquedasFallidas
            .AsNoTracking().Where(b => b.Termino.StartsWith(tag)).ToListAsync();
        var row = rows.Should().ContainSingle().Subject;
        row.Termino.Should().Be($"{tag} hotel");
        row.Conteo.Should().Be(2);
        row.SessionId.Should().Be("sess-1");
        row.UpdatedAt.Should().NotBeNull();
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static BusquedaFallida Busqueda(string termino, int conteo, DateTime? createdAt = null, bool atendida = false,
        string? notas = null, string? sessionId = null) => new()
    {
        Id = Guid.NewGuid(),
        Termino = termino,
        Conteo = conteo,
        CreatedAt = createdAt ?? DateTime.UtcNow,
        Atendida = atendida,
        FechaAtencion = atendida ? DateTime.UtcNow : null,
        NotasAdmin = notas,
        SessionId = sessionId,
    };

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static IEnumerable<string?> Terminos(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("termino").GetString()).ToList();

    private async Task<BusquedaFallida> LoadAsync(Guid id)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().BusquedasFallidas
            .AsNoTracking().SingleAsync(b => b.Id == id);
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await SendAsync(HttpMethod.Get, url, UserRole.Viewer);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private async Task SeedAsync(params BusquedaFallida[] busquedas)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.BusquedasFallidas.AddRange(busquedas);
        // CreatedAt is overwritten by SaveChanges for added entities; restore the seeded values afterwards.
        var createdAt = busquedas.ToDictionary(b => b.Id, b => b.CreatedAt);
        await db.SaveChangesAsync();
        foreach (var b in busquedas) b.CreatedAt = createdAt[b.Id];
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role, string? json = null)
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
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

        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (json != null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await _client.SendAsync(request);
    }
}
