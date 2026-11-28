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
/// Characterizes every /api/categorias route over the real HTTP pipeline: status codes, JSON shape
/// (property names and order), Location header, validation errors, soft delete and authorization.
/// Written against the pre-refactor controller; expected values must not change when the vertical moves
/// to Application handlers.
/// </summary>
public sealed class CategoriasEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/categorias";

    private static readonly string[] ItemProperties =
        ["id", "nombre", "slug", "tipo", "icono", "color", "ordenDisplay", "esActiva"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public CategoriasEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET /api/categorias ──────────────────────────────────

    [Fact]
    public async Task Get_Anonymous_Returns200_OnlyActive_InReadShape()
    {
        var tag = NewTag();
        var active = new Categoria { Nombre = $"{tag} A", Slug = $"{tag}-a", Tipo = "Servicio", Icono = "i", Color = "#fff", OrdenDisplay = 3 };
        await SeedAsync(
            active,
            new Categoria { Nombre = $"{tag} B", Slug = $"{tag}-b", EsActiva = false },
            new Categoria { Nombre = $"{tag} C", Slug = $"{tag}-c", IsDeleted = true });

        var response = await _client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var mine = json.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("slug").GetString()!.StartsWith(tag, StringComparison.Ordinal))
            .ToList();
        var item = mine.Should().ContainSingle().Subject;
        PropertyNames(item).Should().Equal(ItemProperties);
        item.GetProperty("id").GetGuid().Should().Be(active.Id);
        item.GetProperty("nombre").GetString().Should().Be($"{tag} A");
        item.GetProperty("tipo").GetString().Should().Be("Servicio");
        item.GetProperty("icono").GetString().Should().Be("i");
        item.GetProperty("color").GetString().Should().Be("#fff");
        item.GetProperty("ordenDisplay").GetInt32().Should().Be(3);
        item.GetProperty("esActiva").GetBoolean().Should().BeTrue();
    }

    // ── GET /api/categorias/{id} and /slug/{slug} ────────────

    [Fact]
    public async Task GetById_ReturnsInactiveToo_AndGetBySlug_ReturnsSameShape()
    {
        var tag = NewTag();
        var inactive = new Categoria { Nombre = tag, Slug = tag, EsActiva = false, Icono = null };
        await SeedAsync(inactive);

        var byId = await _client.GetAsync($"{Route}/{inactive.Id}");
        var bySlug = await _client.GetAsync($"{Route}/slug/{tag}");

        byId.StatusCode.Should().Be(HttpStatusCode.OK);
        bySlug.StatusCode.Should().Be(HttpStatusCode.OK);
        var byIdBody = await byId.Content.ReadAsStringAsync();
        (await bySlug.Content.ReadAsStringAsync()).Should().Be(byIdBody);
        using var json = JsonDocument.Parse(byIdBody);
        PropertyNames(json.RootElement).Should().Equal(ItemProperties);
        json.RootElement.GetProperty("esActiva").GetBoolean().Should().BeFalse();
        json.RootElement.GetProperty("icono").ValueKind.Should().Be(JsonValueKind.Null);
        json.RootElement.GetProperty("tipo").GetString().Should().Be("Atractivo");
    }

    [Theory]
    [InlineData("/00000000-0000-0000-0000-00000000abcd")]
    [InlineData("/slug/no-existe-zz")]
    public async Task GetOne_Unknown_Returns404ProblemDetails(string suffix)
    {
        var response = await _client.GetAsync(Route + suffix);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("status").GetInt32().Should().Be(404);
    }

    [Fact]
    public async Task GetById_SoftDeleted_Returns404()
    {
        var deleted = new Categoria { Nombre = "x", Slug = NewTag(), IsDeleted = true };
        await SeedAsync(deleted);

        (await _client.GetAsync($"{Route}/{deleted.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetById_InvalidGuid_Returns400()
    {
        (await _client.GetAsync($"{Route}/not-a-guid")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── POST /api/categorias ─────────────────────────────────

    [Fact]
    public async Task Post_Anonymous_Returns401_AndViewer_Returns403()
    {
        var body = """{"nombre":"A","slug":"a"}""";

        (await _client.PostAsync(Route, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(HttpMethod.Post, Route, UserRole.Viewer, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Post_EditorOrAbove_Returns201_WithLocation_AndPersists(UserRole role)
    {
        var tag = NewTag();
        var body = $$"""{"nombre":"{{tag}}","slug":"{{tag}}","tipo":"Servicio","icono":"ic","ordenDisplay":4,"esActiva":false,"color":"#000","id":"00000000-0000-0000-0000-000000000001"}""";

        var response = await SendAsync(HttpMethod.Post, Route, role, body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        var id = item.GetProperty("id").GetGuid();
        id.Should().NotBe(Guid.Parse("00000000-0000-0000-0000-000000000001")).And.NotBe(Guid.Empty);
        response.Headers.Location!.ToString().Should().EndWith($"/api/categorias/{id}");
        item.GetProperty("nombre").GetString().Should().Be(tag);
        item.GetProperty("tipo").GetString().Should().Be("Servicio");
        item.GetProperty("icono").GetString().Should().Be("ic");
        item.GetProperty("color").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("ordenDisplay").GetInt32().Should().Be(4);
        item.GetProperty("esActiva").GetBoolean().Should().BeFalse();

        var saved = await FindAsync(id);
        saved.Slug.Should().Be(tag);
        saved.Color.Should().BeNull();
        saved.CreatedBy.Should().Be($"{role}@samaipata.test");
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"tipo\":null")]
    [InlineData(",\"tipo\":\"  \"")]
    public async Task Post_WithoutTipo_Returns400ValidationProblem_AndSavesNothing(string tipo)
    {
        var tag = NewTag();

        var response = await SendAsync(HttpMethod.Post, Route, UserRole.Editor, $$"""{"nombre":"{{tag}}","slug":"{{tag}}"{{tipo}}}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        json.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        var errors = json.RootElement.GetProperty("errors");
        PropertyNames(errors).Should().Equal("Tipo");
        Messages(errors, "Tipo").Should().Equal("El tipo es obligatorio");
        (await _client.GetAsync($"{Route}/slug/{tag}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_Invalid_Returns400ValidationProblem_WithFieldMessages()
    {
        var body = JsonSerializer.Serialize(new { nombre = "", slug = (string?)null, tipo = new string('t', 21), icono = new string('i', 51) });

        var response = await SendAsync(HttpMethod.Post, Route, UserRole.Editor, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = json.RootElement.GetProperty("errors");
        PropertyNames(errors).Should().BeEquivalentTo("Nombre", "Slug", "Tipo", "Icono");
        Messages(errors, "Nombre").Should().Equal("El nombre es obligatorio");
        Messages(errors, "Slug").Should().Equal("El slug es obligatorio");
    }

    // ── PUT /api/categorias/{id} ─────────────────────────────

    [Fact]
    public async Task Put_Anonymous_Returns401_AndViewer_Returns403()
    {
        var url = $"{Route}/{Guid.NewGuid()}";
        var body = """{"nombre":"A","slug":"a"}""";

        (await _client.PutAsync(url, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(HttpMethod.Put, url, UserRole.Viewer, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Put_Unknown_Returns404()
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{Guid.NewGuid()}", UserRole.Editor, """{"nombre":"A","slug":"a","tipo":"Servicio"}""");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"tipo\":null")]
    [InlineData(",\"tipo\":\"  \"")]
    public async Task Put_WithoutTipo_Returns400ValidationProblem_AndKeepsStoredCategoria(string tipo)
    {
        var tag = NewTag();
        var categoria = new Categoria { Nombre = "Old", Slug = tag, Tipo = "Atractivo", Icono = "old", Color = "#abc", OrdenDisplay = 1 };
        await SeedAsync(categoria);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{categoria.Id}", UserRole.Editor,
            $$"""{"nombre":"New","slug":"{{tag}}-n"{{tipo}}}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        json.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        var errors = json.RootElement.GetProperty("errors");
        PropertyNames(errors).Should().Equal("Tipo");
        Messages(errors, "Tipo").Should().Equal("El tipo es obligatorio");
        var saved = await FindAsync(categoria.Id);
        saved.Nombre.Should().Be("Old");
        saved.Tipo.Should().Be("Atractivo");
    }

    [Fact]
    public async Task Put_Existing_Returns204_OverwritesSaveFields_AndKeepsColor()
    {
        var tag = NewTag();
        var categoria = new Categoria { Nombre = "Old", Slug = tag, Tipo = "Atractivo", Icono = "old", Color = "#abc", OrdenDisplay = 1 };
        await SeedAsync(categoria);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{categoria.Id}", UserRole.Editor,
            $$"""{"nombre":"New","slug":"{{tag}}-n","tipo":"Servicio","ordenDisplay":9,"esActiva":false}""");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        var saved = await FindAsync(categoria.Id);
        saved.Nombre.Should().Be("New");
        saved.Slug.Should().Be($"{tag}-n");
        saved.Tipo.Should().Be("Servicio");
        saved.Icono.Should().BeNull();
        saved.Color.Should().Be("#abc");
        saved.OrdenDisplay.Should().Be(9);
        saved.EsActiva.Should().BeFalse();
        saved.UpdatedAt.Should().NotBeNull();
    }

    // ── DELETE /api/categorias/{id} ──────────────────────────

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Delete_NotSuperAdmin_Returns403(UserRole role)
    {
        (await SendAsync(HttpMethod.Delete, $"{Route}/{Guid.NewGuid()}", role, null)).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_Unknown_Returns404()
    {
        (await SendAsync(HttpMethod.Delete, $"{Route}/{Guid.NewGuid()}", UserRole.SuperAdmin, null)).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_Returns204_DeactivatesWithoutSoftDelete()
    {
        var categoria = new Categoria { Nombre = "D", Slug = NewTag() };
        await SeedAsync(categoria);

        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{categoria.Id}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await FindAsync(categoria.Id);
        saved.EsActiva.Should().BeFalse();
        saved.IsDeleted.Should().BeFalse();
        (await _client.GetAsync($"{Route}/{categoria.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static IEnumerable<string?> Messages(JsonElement errors, string key) =>
        errors.GetProperty(key).EnumerateArray().Select(e => e.GetString()).ToList();

    private async Task<Categoria> FindAsync(Guid id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Categorias.IgnoreQueryFilters().AsNoTracking().SingleAsync(c => c.Id == id);
    }

    private async Task SeedAsync(params Categoria[] categorias)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        foreach (var c in categorias)
        {
            if (c.Id == Guid.Empty) c.Id = Guid.NewGuid();
        }

        db.Categorias.AddRange(categorias);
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
