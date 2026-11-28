using System.Net;
using System.Net.Http.Headers;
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
/// Characterizes every /api/ubicaciones route over the real HTTP pipeline: status codes, JSON shape
/// (property names and order), ApiError bodies, slug generation and uniqueness, dependency checks, the
/// move-dependencies action and authorization. Written against the pre-refactor controller; expected values
/// must not change when the vertical moves to Application handlers.
/// </summary>
public sealed class UbicacionesEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/ubicaciones";

    private static readonly string[] ItemProperties =
        ["id", "nombre", "slug", "latitud", "longitud", "direccion", "createdAt", "updatedAt"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public UbicacionesEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET ──────────────────────────────────────────────────

    [Fact]
    public async Task Get_Anonymous_Returns200_AllNotDeleted_InReadShape()
    {
        var tag = NewTag();
        var visible = new Ubicacion { Nombre = tag, Slug = $"{tag}-a", Latitud = -18.17, Longitud = -63.87, Direccion = "Plaza" };
        await SeedAsync(visible, new Ubicacion { Nombre = tag, Slug = $"{tag}-b", IsDeleted = true });

        var response = await _client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("slug").GetString()!.StartsWith(tag, StringComparison.Ordinal))
            .Should().ContainSingle().Subject;
        PropertyNames(item).Should().Equal(ItemProperties);
        item.GetProperty("id").GetGuid().Should().Be(visible.Id);
        item.GetProperty("latitud").GetDouble().Should().Be(-18.17);
        item.GetProperty("longitud").GetDouble().Should().Be(-63.87);
        item.GetProperty("direccion").GetString().Should().Be("Plaza");
        item.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetById_Existing_Returns200_SameShape()
    {
        var ubicacion = new Ubicacion { Nombre = "X", Slug = NewTag() };
        await SeedAsync(ubicacion);

        var response = await _client.GetAsync($"{Route}/{ubicacion.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        PropertyNames(json.RootElement).Should().Equal(ItemProperties);
        json.RootElement.GetProperty("latitud").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetById_Unknown_Returns404ApiError()
    {
        var response = await _client.GetAsync($"{Route}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Ubicación no encontrada","details":null}""");
    }

    [Fact]
    public async Task GetById_NonGuid_Returns404FromRouteConstraint()
    {
        var response = await _client.GetAsync($"{Route}/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    // ── POST ─────────────────────────────────────────────────

    [Fact]
    public async Task Post_Anonymous_Returns401_AndViewer_Returns403()
    {
        (await _client.PostAsync(Route, JsonBody("""{"nombre":"A"}"""))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(HttpMethod.Post, Route, UserRole.Viewer, """{"nombre":"A"}""")).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Post_GeneratesSlugFromNombre_AndSuffixesDuplicates_Returns201WithLocation()
    {
        var tag = NewTag();
        var nombre = $"  ¡{tag} Plaza   Principal!  ";
        var expectedSlug = $"{tag}-plaza-principal";

        var first = await SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre, latitud = -18.1, longitud = -63.8, direccion = "Centro", id = Guid.Empty }));
        var second = await SendAsync(HttpMethod.Post, Route, UserRole.Editor, JsonSerializer.Serialize(new { nombre }));
        var third = await SendAsync(HttpMethod.Post, Route, UserRole.SuperAdmin, JsonSerializer.Serialize(new { nombre = "x", slug = expectedSlug }));

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        var id = item.GetProperty("id").GetGuid();
        id.Should().NotBe(Guid.Empty);
        first.Headers.Location!.ToString().Should().EndWith($"/api/ubicaciones/{id}");
        item.GetProperty("nombre").GetString().Should().Be(nombre);
        item.GetProperty("slug").GetString().Should().Be(expectedSlug);
        item.GetProperty("direccion").GetString().Should().Be("Centro");
        item.GetProperty("latitud").GetDouble().Should().Be(-18.1);

        (await SlugOf(second)).Should().Be($"{expectedSlug}-1");
        (await SlugOf(third)).Should().Be($"{expectedSlug}-2");
        (await FindAsync(id)).CreatedBy.Should().Be("Editor@samaipata.test");
    }

    [Theory]
    [InlineData("!!!")]
    [InlineData("   ")]
    public async Task Post_NombreWithoutSlugChars_GetsRandom8CharSlug(string nombre)
    {
        var response = await SendAsync(HttpMethod.Post, Route, UserRole.Editor, JsonSerializer.Serialize(new { nombre }));

        if (string.IsNullOrWhiteSpace(nombre))
        {
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            return;
        }

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await SlugOf(response)).Should().MatchRegex("^[0-9a-f]{8}$");
    }

    [Fact]
    public async Task Post_Invalid_Returns400ValidationProblem()
    {
        var response = await SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = new string('n', 201), slug = new string('s', 201) }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        PropertyNames(json.RootElement.GetProperty("errors")).Should().BeEquivalentTo("Nombre", "Slug");
    }

    // ── PUT ──────────────────────────────────────────────────

    [Fact]
    public async Task Put_Unknown_Returns404ApiError_AndViewer_Returns403()
    {
        var url = $"{Route}/{Guid.NewGuid()}";

        var response = await SendAsync(HttpMethod.Put, url, UserRole.Editor, """{"nombre":"A","slug":"a"}""");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Ubicación no encontrada","details":null}""");
        (await SendAsync(HttpMethod.Put, url, UserRole.Viewer, """{"nombre":"A"}""")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Put_Returns204_AndStoresAUniqueSlugWhenTheSentOneCollides()
    {
        var tag = NewTag();
        var other = new Ubicacion { Nombre = "Other", Slug = $"{tag}-taken" };
        var target = new Ubicacion { Nombre = "Target", Slug = $"{tag}-mine" };
        await SeedAsync(other, target);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{target.Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Nuevo", slug = $"{tag}-taken", latitud = 1.5, direccion = (string?)null }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        var saved = await FindAsync(target.Id);
        saved.Nombre.Should().Be("Nuevo");
        saved.Slug.Should().Be($"{tag}-taken-1");
        saved.Latitud.Should().Be(1.5);
        saved.Longitud.Should().BeNull();
        saved.UpdatedAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData(",\"slug\":\"\"")]
    [InlineData(",\"slug\":null")]
    [InlineData("")]
    public async Task Put_BlankSlug_StoresTheSlugGeneratedFromTheName(string slug)
    {
        var tag = NewTag();
        var target = new Ubicacion { Nombre = "T", Slug = tag };
        await SeedAsync(target);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{target.Id}", UserRole.Editor, $$"""{"nombre":"Otro Nombre {{tag}}"{{slug}}}""");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(target.Id)).Slug.Should().Be($"otro-nombre-{tag}");
    }

    [Fact]
    public async Task Put_UnchangedSlug_KeepsIt()
    {
        var tag = NewTag();
        var target = new Ubicacion { Nombre = "T", Slug = tag };
        await SeedAsync(target);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{target.Id}", UserRole.Editor, $$"""{"nombre":"Nuevo","slug":"{{tag}}"}""");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(target.Id)).Slug.Should().Be(tag);
    }

    // ── DELETE ───────────────────────────────────────────────

    [Fact]
    public async Task Delete_NotSuperAdmin_Returns403_AndUnknown_Returns404ApiError()
    {
        var url = $"{Route}/{Guid.NewGuid()}";

        (await SendAsync(HttpMethod.Delete, url, UserRole.Editor, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var response = await SendAsync(HttpMethod.Delete, url, UserRole.SuperAdmin, null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Ubicación no encontrada","details":null}""");
    }

    [Fact]
    public async Task Delete_WithDependencies_Returns400ApiError_WithCounts()
    {
        var ubicacion = new Ubicacion { Nombre = "U", Slug = NewTag() };
        await SeedAsync(ubicacion);
        await SeedDependenciesAsync(ubicacion.Id, atractivos: 2, servicios: 1);

        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{ubicacion.Id}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Be(
            """{"code":"DEPENDENCIES_EXIST","message":"No se puede eliminar. Hay 2 atractivo(s) y 1 servicio(s) asociados a esta ubicación.","details":null}""");
    }

    [Fact]
    public async Task Delete_WithoutDependencies_Returns204_AndSoftDeletes()
    {
        var ubicacion = new Ubicacion { Nombre = "U", Slug = NewTag() };
        await SeedAsync(ubicacion);

        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{ubicacion.Id}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(ubicacion.Id)).IsDeleted.Should().BeTrue();
        (await _client.GetAsync($"{Route}/{ubicacion.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── POST {id}/mover ──────────────────────────────────────

    [Fact]
    public async Task Mover_NotSuperAdmin_Returns403()
    {
        (await SendAsync(HttpMethod.Post, $"{Route}/{Guid.NewGuid()}/mover", UserRole.Editor, "{}")).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Mover_UnknownOrigenOrDestino_Returns404ApiError()
    {
        var origen = new Ubicacion { Nombre = "O", Slug = NewTag() };
        await SeedAsync(origen);

        var noOrigen = await SendAsync(HttpMethod.Post, $"{Route}/{Guid.NewGuid()}/mover", UserRole.SuperAdmin,
            $$"""{"ubicacionDestinoId":"{{origen.Id}}"}""");
        var noDestino = await SendAsync(HttpMethod.Post, $"{Route}/{origen.Id}/mover", UserRole.SuperAdmin,
            $$"""{"ubicacionDestinoId":"{{Guid.NewGuid()}}"}""");

        noOrigen.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await noOrigen.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Ubicación de origen no encontrada","details":null}""");
        noDestino.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await noDestino.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Ubicación de destino no encontrada","details":null}""");
    }

    [Fact]
    public async Task Mover_MovesAtractivosAndServicios_Returns200WithCounts()
    {
        var origen = new Ubicacion { Nombre = "O", Slug = NewTag() };
        var destino = new Ubicacion { Nombre = "D", Slug = NewTag() };
        await SeedAsync(origen, destino);
        await SeedDependenciesAsync(origen.Id, atractivos: 1, servicios: 2);

        var response = await SendAsync(HttpMethod.Post, $"{Route}/{origen.Id}/mover", UserRole.SuperAdmin,
            $$"""{"ubicacionDestinoId":"{{destino.Id}}"}""");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(
            """{"message":"Dependencias movidas exitosamente","atractivosMovidos":1,"serviciosMovidos":2}""");
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await db.Atractivos.CountAsync(a => a.UbicacionId == destino.Id)).Should().Be(1);
        (await db.Servicios.CountAsync(s => s.UbicacionId == destino.Id)).Should().Be(2);
        (await db.Servicios.CountAsync(s => s.UbicacionId == origen.Id)).Should().Be(0);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static async Task<string?> SlugOf(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("slug").GetString();
    }

    private async Task<Ubicacion> FindAsync(Guid id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Ubicaciones.IgnoreQueryFilters().AsNoTracking().SingleAsync(u => u.Id == id);
    }

    private async Task SeedAsync(params Ubicacion[] ubicaciones)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Ubicaciones.AddRange(ubicaciones);
        await db.SaveChangesAsync();
    }

    private async Task SeedDependenciesAsync(Guid ubicacionId, int atractivos, int servicios)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        for (var i = 0; i < atractivos; i++)
            db.Atractivos.Add(new Atractivo { Nombre = $"A{i}", Slug = NewTag(), UbicacionId = ubicacionId });
        for (var i = 0; i < servicios; i++)
            db.Servicios.Add(new Servicio { Nombre = $"S{i}", Slug = NewTag(), UbicacionId = ubicacionId });
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role, string? body)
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
        if (body != null)
            request.Content = JsonBody(body);
        return await _client.SendAsync(request);
    }
}
