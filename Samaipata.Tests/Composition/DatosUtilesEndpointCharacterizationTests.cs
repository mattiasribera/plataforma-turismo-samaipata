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
/// Characterizes every /api/DatosUtiles route over the real HTTP pipeline: status codes, JSON shape
/// (property names, casing and order), filtering, sorting, paging, validation errors, authorization and the
/// 60-minute in-memory cache of the emergency contacts. Written against the pre-refactor controller; the
/// expected values must not change when the vertical moves to Application handlers.
/// </summary>
public sealed class DatosUtilesEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] ItemProperties =
        ["id", "categoria", "titulo", "descripcion", "valor", "icono", "telefono", "latitud", "longitud", "ordenDisplay", "esActivo", "esEmergencia"];
    private static readonly string[] PageProperties = ["items", "metadata"];
    private static readonly string[] MetadataProperties =
        ["totalCount", "pageSize", "currentPage", "totalPages", "hasNext", "hasPrevious"];
    private static readonly string[] EmergenciaProperties = ["hospitales", "policia", "farmacias", "otros", "lastUpdated"];
    private static readonly string[] EmergenciaItemProperties =
        ["id", "categoria", "nombre", "descripcion", "telefono", "icono", "latitud", "longitud", "direccion", "ordenDisplay"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public DatosUtilesEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET /api/DatosUtiles ─────────────────────────────────

    [Fact]
    public async Task Get_Anonymous_ReturnsPagedShape_ActiveOnly_DefaultOrder()
    {
        var tag = NewTag();
        await SeedAsync(
            Dato(tag, "Beta", orden: 1, telefono: "700", emergencia: true, lat: -18.2, lng: -63.9),
            Dato(tag, "Alfa", orden: 1),
            Dato(tag, "Cero", orden: 0),
            Dato(tag, "Inactivo", orden: 0, activo: false));

        var response = await _client.GetAsync($"/api/DatosUtiles?categoria={tag}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        PropertyNames(root).Should().Equal(PageProperties);
        var metadata = root.GetProperty("metadata");
        PropertyNames(metadata).Should().Equal(MetadataProperties);
        metadata.GetProperty("totalCount").GetInt32().Should().Be(3);
        metadata.GetProperty("pageSize").GetInt32().Should().Be(10);
        metadata.GetProperty("currentPage").GetInt32().Should().Be(1);
        metadata.GetProperty("totalPages").GetInt32().Should().Be(1);
        metadata.GetProperty("hasNext").GetBoolean().Should().BeFalse();
        metadata.GetProperty("hasPrevious").GetBoolean().Should().BeFalse();

        var items = root.GetProperty("items").EnumerateArray().ToList();
        items.Select(i => i.GetProperty("titulo").GetString()).Should().Equal("Cero", "Alfa", "Beta");
        foreach (var item in items) PropertyNames(item).Should().Equal(ItemProperties);

        // The list returns every stored field, the same projection as create.
        var beta = items[2];
        beta.GetProperty("telefono").GetString().Should().Be("700");
        beta.GetProperty("latitud").GetDouble().Should().Be(-18.2);
        beta.GetProperty("longitud").GetDouble().Should().Be(-63.9);
        beta.GetProperty("esEmergencia").GetBoolean().Should().BeTrue();
        beta.GetProperty("esActivo").GetBoolean().Should().BeTrue();
        beta.GetProperty("descripcion").GetString().Should().Be("desc Beta");
        beta.GetProperty("valor").GetString().Should().Be("val");
        beta.GetProperty("icono").GetString().Should().Be("ico");
    }

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Get_EditorOrAbove_IncludesInactive(UserRole role)
    {
        var tag = NewTag();
        await SeedAsync(Dato(tag, "Activo", orden: 0), Dato(tag, "Inactivo", orden: 1, activo: false));

        var response = await SendAsync(HttpMethod.Get, $"/api/DatosUtiles?categoria={tag}", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var root = await response.Content.ReadFromJsonAsync<JsonElement>();
        root.GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(2);
        Titulos(root).Should().Equal("Activo", "Inactivo");
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task Get_BelowEditor_ExcludesInactive(UserRole role)
    {
        var tag = NewTag();
        await SeedAsync(Dato(tag, "Activo", orden: 0), Dato(tag, "Inactivo", orden: 1, activo: false));

        var response = await SendAsync(HttpMethod.Get, $"/api/DatosUtiles?categoria={tag}", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Titulos(await response.Content.ReadFromJsonAsync<JsonElement>()).Should().Equal("Activo");
    }

    [Fact]
    public async Task Get_SearchesTituloAndDescripcion_CaseInsensitive()
    {
        var tag = NewTag();
        await SeedAsync(
            Dato(tag, "Hospital MAYOR", orden: 0),
            Dato(tag, "Farmacia", orden: 1, descripcion: "cerca del hospital"),
            Dato(tag, "Policia", orden: 2));

        var root = await GetJsonAsync($"/api/DatosUtiles?categoria={tag}&search=HOSPITAL");

        root.GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(2);
        Titulos(root).Should().Equal("Hospital MAYOR", "Farmacia");
    }

    [Theory]
    [InlineData("sortBy=titulo&sortDirection=Desc", new[] { "C", "B", "A" })]
    [InlineData("sortBy=TITULO", new[] { "A", "B", "C" })]
    [InlineData("sortBy=orden&sortDirection=desc", new[] { "A", "C", "B" })]
    [InlineData("sortBy=categoria", new[] { "B", "A", "C" })]
    public async Task Get_Sorts(string sort, string[] expected)
    {
        var tag = NewTag();
        await SeedAsync(Dato(tag, "B", orden: 1), Dato(tag, "A", orden: 3), Dato(tag, "C", orden: 2));

        var root = await GetJsonAsync($"/api/DatosUtiles?categoria={tag}&{sort}");

        // Same categoria for every row, so "categoria" sorting keeps the store order (insertion order in InMemory).
        Titulos(root).Should().Equal(expected);
    }

    [Fact]
    public async Task Get_Paginates_AndCapsPageSizeAt50()
    {
        var tag = NewTag();
        await SeedAsync(Enumerable.Range(0, 5).Select(i => Dato(tag, $"T{i}", orden: i)).ToArray());

        var page2 = await GetJsonAsync($"/api/DatosUtiles?categoria={tag}&page=2&pageSize=2");
        Titulos(page2).Should().Equal("T2", "T3");
        var metadata = page2.GetProperty("metadata");
        metadata.GetProperty("totalPages").GetInt32().Should().Be(3);
        metadata.GetProperty("hasNext").GetBoolean().Should().BeTrue();
        metadata.GetProperty("hasPrevious").GetBoolean().Should().BeTrue();

        var capped = await GetJsonAsync($"/api/DatosUtiles?categoria={tag}&pageSize=1000");
        capped.GetProperty("metadata").GetProperty("pageSize").GetInt32().Should().Be(50);
    }

    [Fact]
    public async Task Get_NonNumericPage_Returns400()
    {
        var response = await _client.GetAsync("/api/DatosUtiles?page=abc");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── GET /api/DatosUtiles/categorias ──────────────────────

    [Fact]
    public async Task GetCategorias_Anonymous_ReturnsDistinctActiveCategorias()
    {
        var tag = NewTag();
        await SeedAsync(
            Dato($"{tag}-a", "1", orden: 0),
            Dato($"{tag}-a", "2", orden: 0),
            Dato($"{tag}-b", "3", orden: 0),
            Dato($"{tag}-off", "4", orden: 0, activo: false));

        var response = await _client.GetAsync("/api/DatosUtiles/categorias");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var categorias = (await response.Content.ReadFromJsonAsync<List<string>>())!;
        categorias.Where(c => c.StartsWith(tag)).Should().BeEquivalentTo($"{tag}-a", $"{tag}-b");
        categorias.Should().OnlyHaveUniqueItems();
    }

    // ── GET /api/DatosUtiles/{id} ────────────────────────────

    [Fact]
    public async Task GetById_Anonymous_ReturnsFullItem()
    {
        var tag = NewTag();
        var dato = Dato(tag, "Uno", orden: 4, telefono: "700", emergencia: true, lat: -18.2, lng: -63.9);
        await SeedAsync(dato);

        var response = await _client.GetAsync($"/api/DatosUtiles/{dato.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        item.GetProperty("id").GetGuid().Should().Be(dato.Id);
        item.GetProperty("titulo").GetString().Should().Be("Uno");
        item.GetProperty("ordenDisplay").GetInt32().Should().Be(4);
        item.GetProperty("esActivo").GetBoolean().Should().BeTrue();
        item.GetProperty("telefono").GetString().Should().Be("700");
        item.GetProperty("latitud").GetDouble().Should().Be(-18.2);
        item.GetProperty("longitud").GetDouble().Should().Be(-63.9);
        item.GetProperty("esEmergencia").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task GetById_Inactive_Anonymous_Returns404()
    {
        var dato = Dato(NewTag(), "Uno", orden: 0, activo: false);
        await SeedAsync(dato);

        var response = await _client.GetAsync($"/api/DatosUtiles/{dato.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task GetById_Inactive_BelowEditor_Returns404(UserRole role)
    {
        var dato = Dato(NewTag(), "Uno", orden: 0, activo: false);
        await SeedAsync(dato);

        var response = await SendAsync(HttpMethod.Get, $"/api/DatosUtiles/{dato.Id}", role);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task GetById_Inactive_EditorOrAbove_ReturnsItem(UserRole role)
    {
        var dato = Dato(NewTag(), "Uno", orden: 0, telefono: "700", activo: false);
        await SeedAsync(dato);

        var response = await SendAsync(HttpMethod.Get, $"/api/DatosUtiles/{dato.Id}", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = await response.Content.ReadFromJsonAsync<JsonElement>();
        item.GetProperty("esActivo").GetBoolean().Should().BeFalse();
        item.GetProperty("telefono").GetString().Should().Be("700");
    }

    [Fact]
    public async Task GetById_Missing_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/DatosUtiles/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetInt32().Should().Be(404);
        body.GetProperty("title").GetString().Should().Be("Not Found");
    }

    [Fact]
    public async Task GetById_InvalidGuid_Returns400()
    {
        var response = await _client.GetAsync("/api/DatosUtiles/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── POST /api/DatosUtiles ────────────────────────────────

    [Fact]
    public async Task Post_Anonymous_Returns401()
    {
        var response = await _client.PostAsync("/api/DatosUtiles", JsonBody(ValidPayload("x")));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    public async Task Post_BelowEditor_Returns403(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", role, ValidPayload("x"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Post_EditorOrAbove_Returns201_WithFullMapping(UserRole role)
    {
        var tag = NewTag();
        var payload = $$"""
            {"id":"00000000-0000-0000-0000-000000000001","categoria":"{{tag}}","titulo":"Nuevo","descripcion":"d","valor":"v",
             "icono":"i","telefono":"71234567","latitud":-18.1,"longitud":-63.8,"ordenDisplay":7,"esActivo":true,"esEmergencia":true}
            """;

        var response = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", role, payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(ItemProperties);
        var id = item.GetProperty("id").GetGuid();
        id.Should().NotBe(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        response.Headers.Location!.ToString().Should().EndWith($"/api/DatosUtiles/{id}");
        item.GetProperty("categoria").GetString().Should().Be(tag);
        item.GetProperty("telefono").GetString().Should().Be("71234567");
        item.GetProperty("latitud").GetDouble().Should().Be(-18.1);
        item.GetProperty("longitud").GetDouble().Should().Be(-63.8);
        item.GetProperty("ordenDisplay").GetInt32().Should().Be(7);
        item.GetProperty("esEmergencia").GetBoolean().Should().BeTrue();

        using var scope = _factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().DatosUtiles.FindAsync(id);
        saved!.Titulo.Should().Be("Nuevo");
        saved.Telefono.Should().Be("71234567");
        saved.EsEmergencia.Should().BeTrue();
    }

    [Fact]
    public async Task Post_MissingRequired_Returns400ValidationProblem()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", UserRole.Editor, """{"categoria":"","titulo":""}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        var errors = body.GetProperty("errors");
        Messages(errors, "Categoria").Should().Equal("La categoría es obligatoria");
        Messages(errors, "Titulo").Should().Equal("El título es obligatorio");
    }

    [Fact]
    public async Task Post_TooLongTitulo_Returns400ValidationProblem()
    {
        var payload = $$"""{"categoria":"c","titulo":"{{new string('t', 101)}}"}""";

        var response = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", UserRole.Editor, payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errors").TryGetProperty("Titulo", out _).Should().BeTrue();
    }

    // ── PUT /api/DatosUtiles/{id} ────────────────────────────

    [Fact]
    public async Task Put_Anonymous_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/DatosUtiles/{Guid.NewGuid()}") { Content = JsonBody(ValidPayload("x")) };
        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Put_Viewer_Returns403()
    {
        var response = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{Guid.NewGuid()}", UserRole.Viewer, ValidPayload("x"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Put_Missing_Returns400WithMessageBody()
    {
        var response = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{Guid.NewGuid()}", UserRole.Editor, ValidPayload("x"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"message":"Error al actualizar el dato útil. Verifique el ID."}""");
    }

    [Fact]
    public async Task Put_Existing_Returns204_AndOverwritesAllFields()
    {
        var tag = NewTag();
        var dato = Dato(tag, "Viejo", orden: 1);
        await SeedAsync(dato);
        var payload = $$"""
            {"categoria":"{{tag}}","titulo":"Nuevo","telefono":"7","latitud":1.5,"longitud":2.5,"ordenDisplay":9,"esActivo":false,"esEmergencia":false}
            """;

        var response = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{dato.Id}", UserRole.Editor, payload);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        using var scope = _factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().DatosUtiles.AsNoTracking().SingleAsync(d => d.Id == dato.Id);
        saved.Titulo.Should().Be("Nuevo");
        saved.Descripcion.Should().BeNull();
        saved.Valor.Should().BeNull();
        saved.Telefono.Should().Be("7");
        saved.Latitud.Should().Be(1.5);
        saved.OrdenDisplay.Should().Be(9);
        saved.EsActivo.Should().BeFalse();
        saved.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Put_Inactive_Returns204_AndCanReactivate()
    {
        var tag = NewTag();
        var dato = Dato(tag, "Dormido", orden: 0, activo: false);
        await SeedAsync(dato);

        var response = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{dato.Id}", UserRole.Editor,
            $$"""{"categoria":"{{tag}}","titulo":"Dormido","esActivo":true,"esEmergencia":false}""");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Titulos(await GetJsonAsync($"/api/DatosUtiles?categoria={tag}")).Should().Equal("Dormido");
    }

    // ── DELETE /api/DatosUtiles/{id} ─────────────────────────

    [Theory]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Delete_NotSuperAdmin_Returns403(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Delete, $"/api/DatosUtiles/{Guid.NewGuid()}", role);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        var response = await SendAsync(HttpMethod.Delete, $"/api/DatosUtiles/{Guid.NewGuid()}", UserRole.SuperAdmin);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Existing_DeactivatesInsteadOfDeleting_AndRepeatsWith404()
    {
        var tag = NewTag();
        var dato = Dato(tag, "Borrar", orden: 0);
        await SeedAsync(dato);

        var response = await SendAsync(HttpMethod.Delete, $"/api/DatosUtiles/{dato.Id}", UserRole.SuperAdmin);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using (var scope = _factory.Services.CreateScope())
        {
            var saved = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().DatosUtiles.AsNoTracking().SingleAsync(d => d.Id == dato.Id);
            saved.EsActivo.Should().BeFalse();
            saved.IsDeleted.Should().BeFalse();
        }

        // An inactive row is not found for writes that deactivate it again.
        var again = await SendAsync(HttpMethod.Delete, $"/api/DatosUtiles/{dato.Id}", UserRole.SuperAdmin);
        again.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetJsonAsync($"/api/DatosUtiles?categoria={tag}")).GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    // ── GET /api/DatosUtiles/emergencias ─────────────────────

    [Fact]
    public async Task Emergencias_Anonymous_GroupsActiveEmergencyContactsByCategoria()
    {
        var tag = NewTag();
        await SeedAsync(
            Dato("hospital", $"{tag} H2", orden: 2, telefono: "1", emergencia: true),
            Dato("HOSPITAL", $"{tag} H1", orden: 1, telefono: "2", emergencia: true),
            Dato("Policía", $"{tag} P1", orden: 0, emergencia: true),
            Dato("policia", $"{tag} P2", orden: 1, emergencia: true),
            Dato("Farmacia", $"{tag} F", orden: 0, emergencia: true, lat: -18.1, lng: -63.8),
            Dato("Bomberos", $"{tag} B", orden: 0, emergencia: true),
            Dato("Hospital", $"{tag} NoEmergencia", orden: 0),
            Dato("Hospital", $"{tag} Inactivo", orden: 0, emergencia: true, activo: false));
        await InvalidateEmergencyCacheThroughApiAsync();

        var response = await _client.GetAsync("/api/DatosUtiles/emergencias");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        PropertyNames(root).Should().Equal(EmergenciaProperties);
        root.GetProperty("lastUpdated").GetDateTime().Kind.Should().Be(DateTimeKind.Utc);
        Nombres(root, "hospitales", tag).Should().Equal($"{tag} H1", $"{tag} H2");
        Nombres(root, "policia", tag).Should().Equal($"{tag} P1", $"{tag} P2");
        Nombres(root, "farmacias", tag).Should().Equal($"{tag} F");
        Nombres(root, "otros", tag).Should().Equal($"{tag} B");

        var hospital = root.GetProperty("hospitales").EnumerateArray().First(e => e.GetProperty("nombre").GetString() == $"{tag} H1");
        PropertyNames(hospital).Should().Equal(EmergenciaItemProperties);
        hospital.GetProperty("categoria").GetString().Should().Be("HOSPITAL");
        hospital.GetProperty("telefono").GetString().Should().Be("2");
        hospital.GetProperty("direccion").ValueKind.Should().Be(JsonValueKind.Null);
        var policia = root.GetProperty("policia").EnumerateArray().First(e => e.GetProperty("nombre").GetString() == $"{tag} P1");
        policia.GetProperty("telefono").GetString().Should().Be(string.Empty);
        var farmacia = root.GetProperty("farmacias").EnumerateArray().First(e => e.GetProperty("nombre").GetString() == $"{tag} F");
        farmacia.GetProperty("latitud").GetDouble().Should().Be(-18.1);
        farmacia.GetProperty("longitud").GetDouble().Should().Be(-63.8);
    }

    [Fact]
    public async Task Emergencias_AreCached_AndWritesTouchingAContactInvalidate()
    {
        await InvalidateEmergencyCacheThroughApiAsync();
        var first = await GetJsonAsync("/api/DatosUtiles/emergencias");
        var tag = NewTag();
        var direct = Dato("Hospital", $"{tag} Directo", orden: 0, emergencia: true);
        await SeedAsync(direct);

        // Written straight to the store: still served from cache, same timestamp.
        var cached = await GetJsonAsync("/api/DatosUtiles/emergencias");
        Nombres(cached, "hospitales", tag).Should().BeEmpty();
        cached.GetProperty("lastUpdated").GetString().Should().Be(first.GetProperty("lastUpdated").GetString());

        // An update that keeps EsEmergencia=true invalidates.
        var set = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{direct.Id}", UserRole.Editor,
            $$"""{"categoria":"Hospital","titulo":"{{tag}} Directo","esActivo":true,"esEmergencia":true}""");
        set.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Nombres(await GetJsonAsync("/api/DatosUtiles/emergencias"), "hospitales", tag).Should().Equal($"{tag} Directo");

        // An update that clears EsEmergencia invalidates too: the former contact leaves the cached list.
        var cleared = await SendAsync(HttpMethod.Put, $"/api/DatosUtiles/{direct.Id}", UserRole.Editor,
            $$"""{"categoria":"Hospital","titulo":"{{tag}} Directo","esActivo":true,"esEmergencia":false}""");
        cleared.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Nombres(await GetJsonAsync("/api/DatosUtiles/emergencias"), "hospitales", tag).Should().BeEmpty();

        // A non-emergency create does not invalidate.
        var other = Dato("Farmacia", $"{tag} Otra", orden: 0, emergencia: true);
        await SeedAsync(other);
        var created = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", UserRole.Editor, ValidPayload($"{tag}-plain"));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        Nombres(await GetJsonAsync("/api/DatosUtiles/emergencias"), "farmacias", tag).Should().BeEmpty();

        // Any delete invalidates, even of a non-emergency row.
        var deleted = await SendAsync(HttpMethod.Delete, $"/api/DatosUtiles/{(await ReadIdAsync(created))}", UserRole.SuperAdmin);
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Nombres(await GetJsonAsync("/api/DatosUtiles/emergencias"), "farmacias", tag).Should().Equal($"{tag} Otra");
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static DatoUtil Dato(string categoria, string titulo, int orden, string? telefono = null, bool emergencia = false,
        bool activo = true, string? descripcion = null, double? lat = null, double? lng = null) => new()
    {
        Id = Guid.NewGuid(),
        Categoria = categoria,
        Titulo = titulo,
        Descripcion = descripcion ?? $"desc {titulo}",
        Valor = "val",
        Icono = "ico",
        Telefono = telefono,
        Latitud = lat,
        Longitud = lng,
        OrdenDisplay = orden,
        EsActivo = activo,
        EsEmergencia = emergencia,
    };

    private static string ValidPayload(string categoria) =>
        $$"""{"categoria":"{{categoria}}","titulo":"Titulo","esActivo":true,"esEmergencia":false}""";

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static IEnumerable<string?> Messages(JsonElement errors, string key) =>
        errors.GetProperty(key).EnumerateArray().Select(e => e.GetString()).ToList();

    private static IEnumerable<string?> Titulos(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("titulo").GetString()).ToList();

    private static IEnumerable<string?> Nombres(JsonElement root, string group, string tag) =>
        root.GetProperty(group).EnumerateArray()
            .Select(i => i.GetProperty("nombre").GetString())
            .Where(n => n != null && n.StartsWith(tag))
            .ToList();

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    private async Task InvalidateEmergencyCacheThroughApiAsync()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/DatosUtiles", UserRole.Editor,
            $$"""{"categoria":"{{NewTag()}}","titulo":"invalidate","esActivo":false,"esEmergencia":true}""");
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await _client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private async Task SeedAsync(params DatoUtil[] datos)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.DatosUtiles.AddRange(datos);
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
        if (json != null) request.Content = JsonBody(json);
        return await _client.SendAsync(request);
    }
}
