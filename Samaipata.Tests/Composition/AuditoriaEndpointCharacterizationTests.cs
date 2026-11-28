using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes /api/auditoria/actividad and /api/auditoria/accesos over the real HTTP pipeline: status codes,
/// JSON shape (property names, casing and order), filters, paging, placeholder values and the SuperAdmin-only
/// policy. Written against the pre-refactor controller; the expected values must not change when the vertical
/// moves to Application handlers.
/// </summary>
public sealed class AuditoriaEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] PageProperties = ["items", "totalCount", "pageSize", "currentPage", "totalPages"];
    private static readonly string[] ActividadProperties =
        ["id", "usuarioId", "emailUsuario", "nombreUsuario", "accion", "entidad", "entidadId", "datosAnterioresJson", "datosNuevosJson", "fecha"];
    private static readonly string[] AccesoProperties =
        ["id", "usuarioId", "emailIntentado", "direccionIp", "navegador", "resultado", "mensajeError", "fecha"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public AuditoriaEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── authorization (controller-level SuperAdminOnly) ──────

    [Theory]
    [InlineData("/api/auditoria/actividad")]
    [InlineData("/api/auditoria/accesos")]
    public async Task Anonymous_Returns401(string url)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/api/auditoria/actividad", UserRole.Viewer)]
    [InlineData("/api/auditoria/actividad", UserRole.Editor)]
    [InlineData("/api/auditoria/actividad", UserRole.Moderador)]
    [InlineData("/api/auditoria/actividad", UserRole.JefeTransito)]
    [InlineData("/api/auditoria/accesos", UserRole.Editor)]
    [InlineData("/api/auditoria/accesos", UserRole.JefeTransito)]
    public async Task NotSuperAdmin_Returns403(string url, UserRole role)
    {
        var response = await SendAsync(url, role);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── GET /api/auditoria/actividad ─────────────────────────

    [Fact]
    public async Task Actividad_ReturnsShape_NewestFirst_WithPlaceholders()
    {
        var tag = NewTag();
        var t0 = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        var usuarioId = Guid.NewGuid();
        var entidadId = Guid.NewGuid();
        await SeedAsync(
            Log(email: $"{tag}@a.com", accion: "Crear", entidad: $"Atractivo{tag}", fecha: t0, usuarioId: usuarioId,
                entidadId: entidadId, antes: "{\"a\":1}", despues: "{\"a\":2}"),
            Log(email: "", accion: "Login", entidad: $"Usuario{tag}", fecha: t0.AddHours(1)));

        var root = await GetJsonAsync($"/api/auditoria/actividad?entidad={tag}");

        PropertyNames(root).Should().Equal(PageProperties);
        root.GetProperty("totalCount").GetInt32().Should().Be(2);
        root.GetProperty("pageSize").GetInt32().Should().Be(30);
        root.GetProperty("currentPage").GetInt32().Should().Be(1);
        root.GetProperty("totalPages").GetInt32().Should().Be(1);

        var items = root.GetProperty("items").EnumerateArray().ToList();
        foreach (var item in items) PropertyNames(item).Should().Equal(ActividadProperties);

        // An empty (not null) email is passed through; the "-"/"Sistema" placeholders only cover null.
        items[0].GetProperty("emailUsuario").GetString().Should().Be(string.Empty);
        items[0].GetProperty("nombreUsuario").GetString().Should().Be(string.Empty);
        items[0].GetProperty("usuarioId").ValueKind.Should().Be(JsonValueKind.Null);
        items[0].GetProperty("datosAnterioresJson").ValueKind.Should().Be(JsonValueKind.Null);

        var crear = items[1];
        crear.GetProperty("usuarioId").GetGuid().Should().Be(usuarioId);
        crear.GetProperty("emailUsuario").GetString().Should().Be($"{tag}@a.com");
        crear.GetProperty("nombreUsuario").GetString().Should().Be($"{tag}@a.com");
        crear.GetProperty("accion").GetString().Should().Be("Crear");
        crear.GetProperty("entidadId").GetGuid().Should().Be(entidadId);
        crear.GetProperty("datosAnterioresJson").GetString().Should().Be("{\"a\":1}");
        crear.GetProperty("datosNuevosJson").GetString().Should().Be("{\"a\":2}");
        crear.GetProperty("fecha").GetDateTime().ToUniversalTime().Should().Be(t0);
    }

    [Fact]
    public async Task Actividad_Filters_EmailAndEntidadContainsIgnoringCase_AccionExact()
    {
        var tag = NewTag();
        await SeedAsync(
            Log(email: $"Ana.{tag}@Mail.com", accion: "Crear", entidad: $"Noticia{tag}"),
            Log(email: $"luis.{tag}@mail.com", accion: "crear", entidad: $"NOTICIA{tag}"),
            Log(email: $"luis.{tag}@mail.com", accion: "Eliminar", entidad: $"Atractivo{tag}"));

        (await TotalAsync($"/api/auditoria/actividad?usuarioEmail=ANA.{tag}")).Should().Be(1);
        (await TotalAsync($"/api/auditoria/actividad?entidad=noticia{tag}")).Should().Be(2);
        (await TotalAsync($"/api/auditoria/actividad?entidad={tag}&accion=Crear")).Should().Be(1);
        (await TotalAsync($"/api/auditoria/actividad?entidad={tag}&accion=%20")).Should().Be(3);
    }

    [Fact]
    public async Task Actividad_Paginates_AndClampsPageSizeTo50()
    {
        var tag = NewTag();
        var t0 = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        await SeedAsync(Enumerable.Range(0, 5).Select(i => Log(email: $"{i}@x", accion: "A", entidad: tag, fecha: t0.AddMinutes(i))).ToArray());

        var root = await GetJsonAsync($"/api/auditoria/actividad?entidad={tag}&page=2&pageSize=2");

        root.GetProperty("totalPages").GetInt32().Should().Be(3);
        root.GetProperty("currentPage").GetInt32().Should().Be(2);
        root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("emailUsuario").GetString())
            .Should().Equal("2@x", "1@x");

        var big = await GetJsonAsync($"/api/auditoria/actividad?entidad={tag}&pageSize=500");
        big.GetProperty("pageSize").GetInt32().Should().Be(50);
    }

    [Theory]
    [InlineData("actividad", 0, 0)]
    [InlineData("actividad", -2, -5)]
    [InlineData("accesos", 0, 0)]
    [InlineData("accesos", -2, -5)]
    public async Task PageAndPageSizeBelowOne_AreRaisedToOne(string route, int page, int pageSize)
    {
        var root = await GetJsonAsync($"/api/auditoria/{route}?page={page}&pageSize={pageSize}");

        root.GetProperty("pageSize").GetInt32().Should().Be(1);
        root.GetProperty("currentPage").GetInt32().Should().Be(1);
        root.GetProperty("totalPages").GetInt32().Should().Be(root.GetProperty("totalCount").GetInt32());
        root.GetProperty("items").GetArrayLength().Should().BeLessThanOrEqualTo(1);
    }

    [Fact]
    public async Task Actividad_NonNumericPage_Returns400()
    {
        var response = await SendAsync("/api/auditoria/actividad?page=x", UserRole.SuperAdmin);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── GET /api/auditoria/accesos ───────────────────────────

    [Fact]
    public async Task Accesos_ReturnsShape_NewestFirst_WithPlaceholders()
    {
        var tag = NewTag();
        var t0 = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        var usuarioId = Guid.NewGuid();
        await SeedAsync(
            Log(intentado: $"{tag}@ok.com", resultado: "Exito", ip: "10.0.0.1", navegador: "Firefox", fecha: t0, usuarioId: usuarioId),
            Log(intentado: $"{tag}@bad.com", resultado: "Fallido", ip: "", navegador: null, error: "Clave incorrecta", fecha: t0.AddMinutes(1)),
            Log(intentado: $"{tag}@none.com", resultado: null, ip: "1.1.1.1", fecha: t0.AddMinutes(2)));

        var root = await GetJsonAsync($"/api/auditoria/accesos?email={tag}");

        PropertyNames(root).Should().Equal(PageProperties);
        root.GetProperty("totalCount").GetInt32().Should().Be(3);
        root.GetProperty("pageSize").GetInt32().Should().Be(30);
        var items = root.GetProperty("items").EnumerateArray().ToList();
        foreach (var item in items) PropertyNames(item).Should().Equal(AccesoProperties);
        items.Select(i => i.GetProperty("emailIntentado").GetString())
            .Should().Equal($"{tag}@none.com", $"{tag}@bad.com", $"{tag}@ok.com");

        items[0].GetProperty("resultado").ValueKind.Should().Be(JsonValueKind.Null);
        items[1].GetProperty("direccionIp").GetString().Should().Be(string.Empty);
        items[1].GetProperty("navegador").GetString().Should().Be("-");
        items[1].GetProperty("mensajeError").GetString().Should().Be("Clave incorrecta");
        items[2].GetProperty("usuarioId").GetGuid().Should().Be(usuarioId);
        items[2].GetProperty("navegador").GetString().Should().Be("Firefox");
        items[2].GetProperty("resultado").GetString().Should().Be("Exito");
        items[2].GetProperty("fecha").GetDateTime().ToUniversalTime().Should().Be(t0);
    }

    [Fact]
    public async Task Accesos_NullEmailIntentado_ReadsAsDash_AndIsExcludedByEmailFilter()
    {
        var tag = NewTag();
        // Dated in the future so it is on the first (newest-first) page of the clamped list.
        await SeedAsync(Log(email: $"{tag}@sistema", accion: "Crear", entidad: tag, intentado: null, resultado: "Exito",
            fecha: DateTime.UtcNow.AddYears(50)));

        var root = await GetJsonAsync("/api/auditoria/accesos?soloExitos=true&pageSize=50");

        var row = root.GetProperty("items").EnumerateArray()
            .Single(i => i.GetProperty("mensajeError").ValueKind == JsonValueKind.String && i.GetProperty("mensajeError").GetString() == tag);
        row.GetProperty("emailIntentado").GetString().Should().Be("-");
        (await TotalAsync($"/api/auditoria/accesos?email=@sistema")).Should().Be(0);
    }

    [Fact]
    public async Task Accesos_FiltersByResultado()
    {
        var tag = NewTag();
        await SeedAsync(
            Log(intentado: $"{tag}@a", resultado: "Exito"),
            Log(intentado: $"{tag}@b", resultado: "Fallido"),
            Log(intentado: $"{tag}@c", resultado: "exito"));

        (await TotalAsync($"/api/auditoria/accesos?email={tag.ToUpperInvariant()}")).Should().Be(3);
        (await TotalAsync($"/api/auditoria/accesos?email={tag}&soloFallidos=true")).Should().Be(1);
        (await TotalAsync($"/api/auditoria/accesos?email={tag}&soloExitos=true")).Should().Be(1);
        (await TotalAsync($"/api/auditoria/accesos?email={tag}&soloExitos=true&soloFallidos=true")).Should().Be(0);
        (await TotalAsync($"/api/auditoria/accesos?email={tag}&soloExitos=false")).Should().Be(3);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static AuditLog Log(string email = "x@x", string accion = "Login", string entidad = "Usuario", DateTime? fecha = null,
        Guid? usuarioId = null, Guid? entidadId = null, string? antes = null, string? despues = null, string? intentado = null,
        string? resultado = null, string ip = "127.0.0.1", string? navegador = null, string? error = null) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        Accion = accion,
        Entidad = entidad,
        Fecha = fecha ?? DateTime.UtcNow,
        UsuarioId = usuarioId,
        EntidadId = entidadId,
        DetallesAntes = antes,
        DetallesDespues = despues,
        EmailIntentado = intentado,
        Resultado = resultado,
        DireccionIp = ip,
        Navegador = navegador,
        MensajeError = error ?? (intentado == null ? entidad : null),
    };

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private async Task<int> TotalAsync(string url) => (await GetJsonAsync(url)).GetProperty("totalCount").GetInt32();

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await SendAsync(url, UserRole.SuperAdmin);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private async Task SeedAsync(params AuditLog[] logs)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AuditLogs.AddRange(logs);
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> SendAsync(string url, UserRole role)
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

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }
}
