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
/// Characterizes every /api/contactos route over the real HTTP pipeline: status codes, JSON shape
/// (property names, casing and order), pagination clamping, search, validation errors and authorization.
/// Written against the pre-refactor controller; the expected values must not change when the vertical moves
/// to Application handlers.
/// </summary>
public sealed class ContactosEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] ItemProperties = ["id", "nombre", "email", "telefono", "mensaje", "fecha"];
    private static readonly string[] PageProperties = ["data", "total", "page", "pageSize"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public ContactosEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET /api/contactos ───────────────────────────────────

    [Fact]
    public async Task Get_Anonymous_Returns401()
    {
        var response = await _client.GetAsync("/api/contactos");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task Get_BelowEditor_Returns403(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/contactos", role);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Get_EditorOrAbove_Returns200(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/contactos", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
    }

    [Fact]
    public async Task Get_ReturnsPagedShape_NewestFirst_WithSearchAcrossFields()
    {
        var tag = NewTag();
        var now = DateTime.UtcNow;
        await SeedAsync(
            new Contacto { Nombre = $"{tag} Ana", Email = "ana@mail.com", Telefono = null, Mensaje = null, CreatedAt = now.AddMinutes(1) },
            new Contacto { Nombre = "Luis", Email = $"luis.{tag}@MAIL.com", Telefono = "700", Mensaje = "Hola", CreatedAt = now.AddMinutes(2) },
            new Contacto { Nombre = $"{tag} Borrado", Email = "b@mail.com", IsDeleted = true, CreatedAt = now.AddMinutes(3) });

        var response = await SendAsync(HttpMethod.Get, $"/api/contactos?search=%20{tag.ToUpperInvariant()}%20&page=1&pageSize=1", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        PropertyNames(root).Should().Equal(PageProperties);
        root.GetProperty("total").GetInt32().Should().Be(2);
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(1);

        var item = root.GetProperty("data").EnumerateArray().Should().ContainSingle().Subject;
        PropertyNames(item).Should().Equal(ItemProperties);
        item.GetProperty("nombre").GetString().Should().Be("Luis");
        item.GetProperty("telefono").GetString().Should().Be("700");
        item.GetProperty("mensaje").GetString().Should().Be("Hola");

        var second = await GetPageAsync($"/api/contactos?search={tag}&page=2&pageSize=1");
        var nullItem = second.GetProperty("data").EnumerateArray().Should().ContainSingle().Subject;
        PropertyNames(nullItem).Should().Equal(ItemProperties);
        nullItem.GetProperty("nombre").GetString().Should().Be($"{tag} Ana");
        nullItem.GetProperty("telefono").ValueKind.Should().Be(JsonValueKind.Null);
        nullItem.GetProperty("mensaje").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("page=0&pageSize=1000", 1, 100)]
    [InlineData("page=-3&pageSize=0", 1, 1)]
    [InlineData("", 1, 20)]
    public async Task Get_ClampsPagination(string queryString, int expectedPage, int expectedPageSize)
    {
        var root = await GetPageAsync($"/api/contactos?{queryString}");

        root.GetProperty("page").GetInt32().Should().Be(expectedPage);
        root.GetProperty("pageSize").GetInt32().Should().Be(expectedPageSize);
    }

    [Fact]
    public async Task Get_NonNumericPage_Returns400()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/contactos?page=abc", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── POST /api/contactos ──────────────────────────────────

    [Fact]
    public async Task Post_Anonymous_Returns201_WithLocationAndItemShape_AndPersistsTrimmedFields()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        var payload = """{"nombre":"  Ana  ","email":" ana@mail.com ","telefono":" ","mensaje":"","origen":"web","id":"00000000-0000-0000-0000-000000000001"}""";

        var response = await _client.PostAsync("/api/contactos", JsonBody(payload));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/api/contactos");
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        var id = item.GetProperty("id").GetGuid();
        id.Should().NotBe(Guid.Parse("00000000-0000-0000-0000-000000000001")).And.NotBe(Guid.Empty);
        item.GetProperty("nombre").GetString().Should().Be("Ana");
        item.GetProperty("email").GetString().Should().Be("ana@mail.com");
        item.GetProperty("telefono").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("mensaje").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("fecha").GetDateTime().ToUniversalTime().Should().BeOnOrAfter(before);

        using var scope = _factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Contactos.FindAsync(id);
        saved.Should().NotBeNull();
        saved!.Nombre.Should().Be("Ana");
        saved.Telefono.Should().BeNull();
        saved.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task Post_WithoutNombre_StoresEmptyNombre()
    {
        var response = await _client.PostAsync("/api/contactos", JsonBody("""{"email":"solo@mail.com"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("nombre").GetString().Should().BeEmpty();
    }

    [Fact]
    public async Task Post_InvalidPayload_Returns400ValidationProblem_WithFieldMessages()
    {
        var payload = JsonSerializer.Serialize(new
        {
            nombre = new string('x', 151),
            email = "not-an-email",
            telefono = new string('1', 31),
            mensaje = new string('m', 2001),
        });

        var response = await _client.PostAsync("/api/contactos", JsonBody(payload));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        root.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        root.GetProperty("status").GetInt32().Should().Be(400);
        var errors = root.GetProperty("errors");
        PropertyNames(errors).Should().BeEquivalentTo("Nombre", "Email", "Telefono", "Mensaje");
        Messages(errors, "Nombre").Should().Equal("El nombre no puede superar los 150 caracteres");
        Messages(errors, "Email").Should().Equal("El email no tiene un formato válido");
        Messages(errors, "Telefono").Should().Equal("El teléfono no puede superar los 30 caracteres");
        Messages(errors, "Mensaje").Should().Equal("El mensaje no puede superar los 2000 caracteres");
    }

    [Fact]
    public async Task Post_BlankEmail_Returns400_WithRequiredAndFormatMessages()
    {
        var response = await _client.PostAsync("/api/contactos", JsonBody("""{"nombre":"Ana","email":"  "}"""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = json.RootElement.GetProperty("errors");
        PropertyNames(errors).Should().Equal("Email");
        Messages(errors, "Email").Should().Equal("El email es obligatorio", "El email no tiene un formato válido");
    }

    [Fact]
    public async Task Post_IsRateLimitedAsPublicEndpoint_61stRequestReturns429()
    {
        // Dedicated host so the 60-per-minute window of the shared fixture is not consumed.
        await using var factory = new SamaipataApiFactory();
        var client = factory.CreateClient();

        for (var i = 0; i < 60; i++)
        {
            var ok = await client.PostAsync("/api/contactos", JsonBody($$"""{"email":"r{{i}}@mail.com"}"""));
            ok.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var limited = await client.PostAsync("/api/contactos", JsonBody("""{"email":"r61@mail.com"}"""));
        limited.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    // ── DELETE /api/contactos/{id} ───────────────────────────

    [Fact]
    public async Task Delete_Anonymous_Returns401()
    {
        var response = await _client.DeleteAsync($"/api/contactos/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Delete_Viewer_Returns403()
    {
        var response = await SendAsync(HttpMethod.Delete, $"/api/contactos/{Guid.NewGuid()}", UserRole.Viewer);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_Unknown_Returns404()
    {
        var response = await SendAsync(HttpMethod.Delete, $"/api/contactos/{Guid.NewGuid()}", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_Returns204_SoftDeletes_AndHidesFromList()
    {
        var tag = NewTag();
        var contacto = new Contacto { Nombre = tag, Email = "del@mail.com" };
        await SeedAsync(contacto);

        var response = await SendAsync(HttpMethod.Delete, $"/api/contactos/{contacto.Id}", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await GetPageAsync($"/api/contactos?search={tag}")).GetProperty("total").GetInt32().Should().Be(0);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await db.Contactos.IgnoreQueryFilters().SingleAsync(c => c.Id == contacto.Id);
        stored.IsDeleted.Should().BeTrue();
        stored.DeletedAt.Should().NotBeNull();

        var again = await SendAsync(HttpMethod.Delete, $"/api/contactos/{contacto.Id}", UserRole.Editor);
        again.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_InvalidGuid_Returns400()
    {
        var response = await SendAsync(HttpMethod.Delete, "/api/contactos/not-a-guid", UserRole.Editor);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static IEnumerable<string?> Messages(JsonElement errors, string key) =>
        errors.GetProperty(key).EnumerateArray().Select(e => e.GetString()).ToList();

    private async Task<JsonElement> GetPageAsync(string url)
    {
        var response = await SendAsync(HttpMethod.Get, url, UserRole.Editor);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private async Task SeedAsync(params Contacto[] contactos)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Contactos.AddRange(contactos);
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role)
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
        return await _client.SendAsync(request);
    }
}
