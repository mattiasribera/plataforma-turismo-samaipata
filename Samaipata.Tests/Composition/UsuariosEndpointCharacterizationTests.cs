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
/// Characterizes every /api/usuarios route over the real HTTP pipeline: the class-level SuperAdminOnly policy,
/// status codes, JSON shape (property names and order, role as text), ApiError bodies, duplicate and self-delete
/// rules, and soft delete. Password hashing is covered by <see cref="PasswordHashingCharacterizationTests"/>.
/// Written against the pre-refactor controller; expected values must not change when the vertical moves to
/// Application handlers.
/// </summary>
public sealed class UsuariosEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/usuarios";
    private const string AdminEmail = "SuperAdmin@samaipata.test";

    private static readonly string[] ItemProperties =
        ["id", "email", "nombre", "rol", "esActivo", "lastLoginAt", "createdAt", "updatedAt"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public UsuariosEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── Authorization (class level) ──────────────────────────

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "")]
    [InlineData("PUT", "/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/00000000-0000-0000-0000-000000000001")]
    public async Task EveryRoute_Anonymous_Returns401_AndBelowSuperAdmin_Returns403(string method, string suffix)
    {
        using var anonymous = new HttpRequestMessage(new HttpMethod(method), Route + suffix);
        (await _client.SendAsync(anonymous)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        foreach (var role in new[] { UserRole.Viewer, UserRole.Editor, UserRole.Moderador, UserRole.JefeTransito })
        {
            (await SendAsync(new HttpMethod(method), Route + suffix, role, method is "POST" or "PUT" ? "{}" : null))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }

    // ── GET ──────────────────────────────────────────────────

    [Fact]
    public async Task Get_ReturnsNotDeletedUsers_InListShape_WithRoleAsText()
    {
        var tag = NewTag();
        var lastLogin = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var user = new Usuario { Id = Guid.NewGuid(), Email = $"{tag}@a.test", Nombre = "Ana", Rol = UserRole.JefeTransito, PasswordHash = "h", LastLoginAt = lastLogin };
        await SeedAsync(user, new Usuario { Id = Guid.NewGuid(), Email = $"{tag}@deleted.test", Nombre = "D", PasswordHash = "h", IsDeleted = true });

        var response = await SendAsync(HttpMethod.Get, Route, UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("email").GetString()!.StartsWith(tag, StringComparison.Ordinal))
            .Should().ContainSingle().Subject;
        PropertyNames(item).Should().Equal(ItemProperties);
        item.GetProperty("id").GetGuid().Should().Be(user.Id);
        item.GetProperty("nombre").GetString().Should().Be("Ana");
        item.GetProperty("rol").GetString().Should().Be("JefeTransito");
        item.GetProperty("esActivo").GetBoolean().Should().BeTrue();
        item.GetProperty("lastLoginAt").GetDateTime().ToUniversalTime().Should().Be(lastLogin);
        item.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetById_Existing_Returns200_Unknown_Returns404ApiError_NonGuid_Returns404()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Email = $"{NewTag()}@a.test", Nombre = "B", Rol = UserRole.Viewer, PasswordHash = "h", EsActivo = false };
        await SeedAsync(user);

        var ok = await SendAsync(HttpMethod.Get, $"{Route}/{user.Id}", UserRole.SuperAdmin, null);
        var missing = await SendAsync(HttpMethod.Get, $"{Route}/{Guid.NewGuid()}", UserRole.SuperAdmin, null);
        var nonGuid = await SendAsync(HttpMethod.Get, $"{Route}/abc", UserRole.SuperAdmin, null);

        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var json = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()))
        {
            PropertyNames(json.RootElement).Should().Equal(ItemProperties);
            json.RootElement.GetProperty("rol").GetString().Should().Be("Viewer");
            json.RootElement.GetProperty("esActivo").GetBoolean().Should().BeFalse();
            json.RootElement.TryGetProperty("passwordHash", out _).Should().BeFalse();
        }

        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await missing.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Usuario no encontrado.","details":null}""");
        nonGuid.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── POST ─────────────────────────────────────────────────

    [Fact]
    public async Task Post_Returns201_WithLocationAndListShape_AndStoresCreatedBy()
    {
        var email = $"{NewTag()}@new.test";

        var response = await SendAsync(HttpMethod.Post, Route, UserRole.SuperAdmin,
            JsonSerializer.Serialize(new { email, password = "Secret-1", nombre = "Nuevo", rol = "Moderador", id = Guid.Empty }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        var id = item.GetProperty("id").GetGuid();
        id.Should().NotBe(Guid.Empty);
        response.Headers.Location!.ToString().Should().EndWith($"/api/usuarios/{id}");
        item.GetProperty("email").GetString().Should().Be(email);
        item.GetProperty("rol").GetString().Should().Be("Moderador");
        item.GetProperty("esActivo").GetBoolean().Should().BeTrue();
        item.GetProperty("lastLoginAt").ValueKind.Should().Be(JsonValueKind.Null);

        var saved = await FindAsync(id);
        saved.CreatedBy.Should().Be(AdminEmail);
        saved.Nombre.Should().Be("Nuevo");
    }

    [Fact]
    public async Task Post_DuplicateEmail_Returns400ApiError()
    {
        var email = $"{NewTag()}@dup.test";
        await SeedAsync(new Usuario { Id = Guid.NewGuid(), Email = email, Nombre = "X", PasswordHash = "h" });

        var response = await SendAsync(HttpMethod.Post, Route, UserRole.SuperAdmin,
            JsonSerializer.Serialize(new { email, password = "Secret-1", nombre = "Y", rol = "Editor" }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"DUPLICATE","message":"Ya existe un usuario con este email.","details":null}""");
    }

    [Fact]
    public async Task Post_Invalid_Returns400ValidationProblem()
    {
        var response = await SendAsync(HttpMethod.Post, Route, UserRole.SuperAdmin,
            JsonSerializer.Serialize(new { email = "nope", password = "123", nombre = new string('n', 101), rol = "Editor" }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        PropertyNames(json.RootElement.GetProperty("errors")).Should().BeEquivalentTo("Email", "Password", "Nombre");
    }

    // ── PUT ──────────────────────────────────────────────────

    [Fact]
    public async Task Put_Existing_Returns204_UpdatesNombreRolEsActivo_KeepsEmailAndHash()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Email = $"{NewTag()}@put.test", Nombre = "Old", Rol = UserRole.Editor, PasswordHash = "keep" };
        await SeedAsync(user);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{user.Id}", UserRole.SuperAdmin,
            """{"nombre":"New","rol":"Viewer","esActivo":false,"email":"other@x.test","passwordHash":"evil"}""");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        var saved = await FindAsync(user.Id);
        saved.Nombre.Should().Be("New");
        saved.Rol.Should().Be(UserRole.Viewer);
        saved.EsActivo.Should().BeFalse();
        saved.Email.Should().Be(user.Email);
        saved.PasswordHash.Should().Be("keep");
        saved.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Put_Unknown_Returns404ApiError()
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{Guid.NewGuid()}", UserRole.SuperAdmin,
            """{"nombre":"N","rol":"Editor","esActivo":true}""");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Usuario no encontrado.","details":null}""");
    }

    // ── DELETE ───────────────────────────────────────────────

    [Fact]
    public async Task Delete_Unknown_Returns404ApiError()
    {
        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{Guid.NewGuid()}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"NOT_FOUND","message":"Usuario no encontrado.","details":null}""");
    }

    [Fact]
    public async Task Delete_Self_Returns400ApiError_AndKeepsUser()
    {
        var self = new Usuario { Id = Guid.NewGuid(), Email = AdminEmail, Nombre = "Me", Rol = UserRole.SuperAdmin, PasswordHash = "h" };
        await SeedAsync(self);

        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{self.Id}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"code":"SELF_DELETE","message":"No puedes eliminarte a ti mismo.","details":null}""");
        (await FindAsync(self.Id)).IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_Other_Returns204_AndSoftDeletes()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Email = $"{NewTag()}@del.test", Nombre = "D", PasswordHash = "h" };
        await SeedAsync(user);

        var response = await SendAsync(HttpMethod.Delete, $"{Route}/{user.Id}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await FindAsync(user.Id);
        saved.IsDeleted.Should().BeTrue();
        saved.DeletedAt.Should().NotBeNull();
        (await SendAsync(HttpMethod.Get, $"{Route}/{user.Id}", UserRole.SuperAdmin, null)).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private async Task<Usuario> FindAsync(Guid id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Usuarios.IgnoreQueryFilters().AsNoTracking().SingleAsync(u => u.Id == id);
    }

    private async Task SeedAsync(params Usuario[] usuarios)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Usuarios.AddRange(usuarios);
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
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _client.SendAsync(request);
    }
}
