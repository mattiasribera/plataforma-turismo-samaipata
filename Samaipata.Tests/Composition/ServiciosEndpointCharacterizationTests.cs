using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes every /api/servicios route over the real HTTP pipeline (EF InMemory): status codes, policies,
/// JSON property names and order, read-model fallbacks, filters, sorting and paging, ApiError and validation
/// bodies, slug and image handling, Cloudinary deletions (faked), soft delete/restore and the destacados limit.
/// The ILIKE text search can only run on PostgreSQL and is covered by ServiciosPostgresCharacterizationTests.
/// Written against the pre-refactor ServicioService; expected values must not change when the vertical moves
/// to Application handlers.
/// </summary>
public sealed class ServiciosEndpointCharacterizationTests : IClassFixture<ServiciosEndpointCharacterizationTests.Host>
{
    private const string Route = "/api/servicios";

    private static readonly string[] ServicioProperties =
        ["id", "nombre", "slug", "descripcion", "subcategoria", "ubicacionId", "categoriaId", "imagenes", "ubicacion",
         "categoria", "categoriaNombre", "precioDesde", "precioHasta", "horarioAtencion", "esActivo", "direccion",
         "whatsApp", "telefono", "latitud", "longitud", "esDestacado"];
    private static readonly string[] ImagenProperties = ["id", "url", "publicId", "orden", "esPrincipal"];
    private static readonly string[] UbicacionSlimProperties = ["id", "nombre", "latitud", "longitud", "direccion"];
    private static readonly string[] CategoriaSlimProperties = ["id", "nombre", "slug"];
    private static readonly string[] MetadataProperties =
        ["totalCount", "pageSize", "currentPage", "totalPages", "hasNext", "hasPrevious"];

    private readonly Host _host;

    public ServiciosEndpointCharacterizationTests(Host host)
    {
        _host = host;
    }

    // ── GET /api/servicios ───────────────────────────────────

    [Fact]
    public async Task List_Anonymous_Returns200_PagedShape_WithCacheHeader_AndExactBareItemJson()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var bare = new Servicio
        {
            Id = Guid.Parse("11111111-2222-3333-4444-000000000001"), Nombre = "Bare", Slug = $"bare-{tag}",
            CategoriaId = categoria.Id,
        };
        await _host.SeedAsync(categoria, bare);

        var response = await _host.Client.GetAsync($"{Route}?categoria={categoria.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().Should().Be("application/json; charset=utf-8");
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Be(
            "{\"items\":[{\"id\":\"11111111-2222-3333-4444-000000000001\",\"nombre\":\"Bare\",\"slug\":\"bare-" + tag + "\"," +
            "\"descripcion\":\"\",\"subcategoria\":null,\"ubicacionId\":null,\"categoriaId\":\"" + categoria.Id + "\"," +
            "\"imagenes\":[],\"ubicacion\":null,\"categoria\":{\"id\":\"" + categoria.Id + "\",\"nombre\":\"Cat " + tag + "\"," +
            "\"slug\":\"" + categoria.Slug + "\"},\"categoriaNombre\":\"Cat " + tag + "\",\"precioDesde\":0,\"precioHasta\":0," +
            "\"horarioAtencion\":\"Consultar\",\"esActivo\":true,\"direccion\":\"Samaipata, Bolivia\",\"whatsApp\":\"\"," +
            "\"telefono\":\"\",\"latitud\":-18.179,\"longitud\":-63.876,\"esDestacado\":false}]," +
            "\"metadata\":{\"totalCount\":1,\"pageSize\":10,\"currentPage\":1,\"totalPages\":1,\"hasNext\":false,\"hasPrevious\":false}}");
    }

    [Fact]
    public async Task List_FullItem_MapsUbicacionFallbacks_AndOrdersImages()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var ubicacion = new Ubicacion
        {
            Id = Guid.NewGuid(), Nombre = $"Ubi {tag}", Slug = $"u-{tag}", Latitud = -18.2, Longitud = -63.9, Direccion = "Calle 1",
        };
        var servicio = Servicio($"Full {tag}", categoria.Id);
        servicio.UbicacionId = ubicacion.Id;
        servicio.Descripcion = "Desc";
        servicio.Subcategoria = "Hostal";
        servicio.PrecioDesde = 10.5m;
        servicio.PrecioHasta = 20m;
        servicio.HorarioAtencion = "8-18";
        servicio.WhatsApp = "591";
        servicio.Telefono = "333";
        servicio.EsDestacado = true;
        servicio.Imagenes =
        [
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://img/2", Orden = 2, PublicId = "p2" },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://img/0", Orden = 0, EsPrincipal = true },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://img/1", Orden = 1 },
        ];
        await _host.SeedAsync(categoria, ubicacion, servicio);

        var item = (await ItemsAsync($"{Route}?categoria={categoria.Slug}")).Single();

        PropertyNames(item).Should().Equal(ServicioProperties);
        item.GetProperty("descripcion").GetString().Should().Be("Desc");
        item.GetProperty("subcategoria").GetString().Should().Be("Hostal");
        item.GetProperty("ubicacionId").GetGuid().Should().Be(ubicacion.Id);
        PropertyNames(item.GetProperty("ubicacion")).Should().Equal(UbicacionSlimProperties);
        item.GetProperty("ubicacion").GetProperty("direccion").GetString().Should().Be("Calle 1");
        PropertyNames(item.GetProperty("categoria")).Should().Equal(CategoriaSlimProperties);
        item.GetProperty("imagenes").EnumerateArray().Select(i => i.GetProperty("url").GetString())
            .Should().Equal("https://img/0", "https://img/1", "https://img/2");
        PropertyNames(item.GetProperty("imagenes")[0]).Should().Equal(ImagenProperties);
        item.GetProperty("imagenes")[0].GetProperty("esPrincipal").GetBoolean().Should().BeTrue();
        item.GetProperty("imagenes")[2].GetProperty("publicId").GetString().Should().Be("p2");
        item.GetProperty("precioDesde").GetRawText().Should().Be("10.5");
        item.GetProperty("precioHasta").GetRawText().Should().Be("20");
        item.GetProperty("horarioAtencion").GetString().Should().Be("8-18");
        item.GetProperty("direccion").GetString().Should().Be("Calle 1");
        item.GetProperty("whatsApp").GetString().Should().Be("591");
        item.GetProperty("telefono").GetString().Should().Be("333");
        item.GetProperty("latitud").GetDouble().Should().Be(-18.2);
        item.GetProperty("longitud").GetDouble().Should().Be(-63.9);
        item.GetProperty("esDestacado").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task List_ExcludesInactive_DeletedAt_AndSoftDeleted()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var inactive = Servicio($"Inactivo {tag}", categoria.Id);
        inactive.EsActivo = false;
        var deletedAt = Servicio($"DeletedAt {tag}", categoria.Id);
        deletedAt.DeletedAt = DateTime.UtcNow;
        var softDeleted = Servicio($"Borrado {tag}", categoria.Id);
        softDeleted.IsDeleted = true;
        await _host.SeedAsync(categoria, Servicio($"Visible {tag}", categoria.Id), inactive, deletedAt, softDeleted);

        (await NamesAsync($"{Route}?categoria={categoria.Slug}")).Should().Equal($"Visible {tag}");
    }

    [Fact]
    public async Task List_DestacadosAlwaysFirst_ThenNombre_ByDefaultAndForEveryNombreSort()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var destacado = Servicio("Beta", categoria.Id);
        destacado.EsDestacado = true;
        await _host.SeedAsync(categoria, Servicio("Zeta", categoria.Id), destacado, Servicio("Alfa", categoria.Id));

        // QueryParameters.SortBy defaults to "Nombre"; an unknown sortBy also sorts by name and ignores the direction.
        (await NamesAsync($"{Route}?categoria={categoria.Slug}")).Should().Equal("Beta", "Alfa", "Zeta");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&sortBy=otro&sortDirection=desc"))
            .Should().Equal("Beta", "Alfa", "Zeta");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&sortBy=NOMBRE&sortDirection=DESC"))
            .Should().Equal("Beta", "Zeta", "Alfa");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&sortBy=nombre")).Should().Equal("Beta", "Alfa", "Zeta");
    }

    [Fact]
    public async Task List_SortByPrecio_AscAndDesc_DestacadosFirst()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var caro = Servicio("Caro", categoria.Id);
        caro.PrecioDesde = 100m;
        var destacado = Servicio("Destacado", categoria.Id);
        destacado.PrecioDesde = 70m;
        destacado.EsDestacado = true;
        var barato = Servicio("Barato", categoria.Id);
        barato.PrecioDesde = 5m;
        var medio = Servicio("Medio", categoria.Id);
        medio.PrecioDesde = 50m;
        await _host.SeedAsync(categoria, caro, barato, destacado, medio);

        (await NamesAsync($"{Route}?categoria={categoria.Slug}&sortBy=precio"))
            .Should().Equal("Destacado", "Barato", "Medio", "Caro");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&sortBy=precio&sortDirection=desc"))
            .Should().Equal("Destacado", "Caro", "Medio", "Barato");
    }

    [Fact]
    public async Task List_FiltersByDestacadosAndSubcategoria()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var destacado = Servicio("D", categoria.Id);
        destacado.EsDestacado = true;
        destacado.Subcategoria = "Hostal";
        var normal = Servicio("N", categoria.Id);
        normal.Subcategoria = $"Sub {tag}";
        await _host.SeedAsync(categoria, destacado, normal);

        (await NamesAsync($"{Route}?categoria={categoria.Slug}&destacados=true")).Should().Equal("D");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&destacados=false")).Should().Equal("N");
        (await NamesAsync($"{Route}?subcategoria=Sub%20{tag}")).Should().Equal("N");
        (await NamesAsync($"{Route}?categoria={categoria.Slug}&subcategoria=hostal")).Should().BeEmpty();
    }

    [Fact]
    public async Task List_Pagination_MetadataAndPageSizeClampedTo50()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        await _host.SeedAsync([categoria, .. Enumerable.Range(0, 5).Select(i => Servicio($"S{i}", categoria.Id))]);

        var root = await JsonAsync($"{Route}?categoria={categoria.Slug}&page=2&pageSize=2");
        root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("nombre").GetString()).Should().Equal("S2", "S3");
        var metadata = root.GetProperty("metadata");
        PropertyNames(metadata).Should().Equal(MetadataProperties);
        metadata.GetRawText().Should().Be(
            "{\"totalCount\":5,\"pageSize\":2,\"currentPage\":2,\"totalPages\":3,\"hasNext\":true,\"hasPrevious\":true}");

        var clamped = await JsonAsync($"{Route}?categoria={categoria.Slug}&pageSize=500");
        clamped.GetProperty("metadata").GetProperty("pageSize").GetInt32().Should().Be(50);

        var beyond = await JsonAsync($"{Route}?categoria={categoria.Slug}&page=9&pageSize=2");
        beyond.GetProperty("items").GetArrayLength().Should().Be(0);
        beyond.GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public async Task List_PageBelowOne_IsTreatedAsPageOne(int page)
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        await _host.SeedAsync([categoria, .. Enumerable.Range(0, 3).Select(i => Servicio($"S{i}", categoria.Id))]);

        var root = await JsonAsync($"{Route}?categoria={categoria.Slug}&page={page}&pageSize=2");

        root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("nombre").GetString()).Should().Equal("S0", "S1");
        root.GetProperty("metadata").GetRawText().Should().Be(
            "{\"totalCount\":3,\"pageSize\":2,\"currentPage\":1,\"totalPages\":2,\"hasNext\":true,\"hasPrevious\":false}");
    }

    [Fact]
    public async Task List_NonNumericPage_Returns400ValidationProblem()
    {
        var response = await _host.Client.GetAsync($"{Route}?page=abc");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var root = await ReadJsonAsync(response);
        root.GetProperty("errors").GetProperty("Page").EnumerateArray().Single().GetString()
            .Should().Be("The value 'abc' is not valid for Page.");
    }

    // ── GET /api/servicios/slug/{slug} ───────────────────────

    [Fact]
    public async Task GetBySlug_IsCaseInsensitive_AndSkipsInactiveAndDeletedAt()
    {
        var tag = NewTag();
        var visible = Servicio($"Visible {tag}", null);
        visible.Slug = $"visible-{tag}";
        var inactive = Servicio("Inactivo", null);
        inactive.Slug = $"inactivo-{tag}";
        inactive.EsActivo = false;
        var deletedAt = Servicio("DeletedAt", null);
        deletedAt.Slug = $"deletedat-{tag}";
        deletedAt.DeletedAt = DateTime.UtcNow;
        await _host.SeedAsync(visible, inactive, deletedAt);

        var response = await _host.Client.GetAsync($"{Route}/slug/VISIBLE-{tag.ToUpperInvariant()}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal(ServicioProperties);
        json.GetProperty("id").GetGuid().Should().Be(visible.Id);

        foreach (var slug in new[] { $"inactivo-{tag}", $"deletedat-{tag}", $"nada-{tag}" })
        {
            var notFound = await _host.Client.GetAsync($"{Route}/slug/{slug}");
            notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
            notFound.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
            (await notFound.Content.ReadAsStringAsync()).Should()
                .Be($"{{\"code\":\"NOT_FOUND\",\"message\":\"Servicio '{slug}' no encontrado.\",\"details\":null}}");
        }
    }

    // ── GET /api/servicios/{id} ──────────────────────────────

    [Fact]
    public async Task GetById_Active_Returns200_InactiveDeletedAtAndSoftDeletedReturn404ProblemDetails()
    {
        var tag = NewTag();
        var active = Servicio($"A {tag}", null);
        // Like GET by slug and the list: inactive, DeletedAt and soft-deleted rows are hidden.
        var deletedAt = Servicio($"D {tag}", null);
        deletedAt.DeletedAt = DateTime.UtcNow;
        var inactive = Servicio($"I {tag}", null);
        inactive.EsActivo = false;
        var softDeleted = Servicio($"S {tag}", null);
        softDeleted.IsDeleted = true;
        await _host.SeedAsync(active, deletedAt, inactive, softDeleted);

        var ok = await _host.Client.GetAsync($"{Route}/{active.Id}");
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        ok.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        PropertyNames(await ReadJsonAsync(ok)).Should().Equal(ServicioProperties);

        foreach (var id in new[] { deletedAt.Id, inactive.Id, softDeleted.Id, Guid.NewGuid() })
        {
            var notFound = await _host.Client.GetAsync($"{Route}/{id}");
            notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
            notFound.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
            var problem = await ReadJsonAsync(notFound);
            PropertyNames(problem).Should().Equal("type", "title", "status", "traceId");
            problem.GetProperty("title").GetString().Should().Be("Not Found");
        }
    }

    [Fact]
    public async Task GetById_NonGuid_Returns400ValidationProblem()
    {
        var response = await _host.Client.GetAsync($"{Route}/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var root = await ReadJsonAsync(response);
        root.GetProperty("errors").GetProperty("id").EnumerateArray().Single().GetString()
            .Should().Be("The value 'not-a-guid' is not valid.");
    }

    // ── GET /api/servicios/{id}/relacionados ─────────────────

    [Fact]
    public async Task Related_WithRadio_SameCategoria_ActiveWithCoordinates_WithinRadius_OrderedByDistance_Take()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var otraCategoria = Categoria($"o{tag}");
        var baseServicio = At("Base", categoria.Id, -18.0, -63.0);
        var near = At("Near", categoria.Id, -18.01, -63.0);
        var mid = At("Mid", categoria.Id, -18.1, -63.0);
        var far = At("Far", categoria.Id, -19.0, -63.0);
        var noCoords = Servicio("NoCoords", categoria.Id);
        var inactive = At("Inactive", categoria.Id, -18.0, -63.0);
        inactive.EsActivo = false;
        var otherCat = At("OtherCat", otraCategoria.Id, -18.0, -63.0);
        var deletedAt = At("DeletedAt", categoria.Id, -18.05, -63.0);
        deletedAt.DeletedAt = DateTime.UtcNow;
        await _host.SeedAsync(categoria, otraCategoria, baseServicio, near, mid, far, noCoords, inactive, otherCat, deletedAt);

        var response = await _host.Client.GetAsync($"{Route}/{baseServicio.Id}/relacionados?radioKm=50");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        var items = (await ReadJsonAsync(response)).EnumerateArray().ToList();
        items.Select(i => i.GetProperty("nombre").GetString()).Should().Equal("Near", "Mid");
        PropertyNames(items[0]).Should().Equal(ServicioProperties);

        (await RelatedNamesAsync(baseServicio.Id, "?radioKm=500&take=2")).Should().Equal("Near", "Mid");
    }

    [Fact]
    public async Task Related_WithoutRadio_ReturnsUpToTakeFromSameCategoria_IncludingWithoutCoordinates()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var baseServicio = Servicio("Base", categoria.Id);
        await _host.SeedAsync([categoria, baseServicio, .. Enumerable.Range(0, 6).Select(i => Servicio($"R{i}", categoria.Id))]);

        (await RelatedNamesAsync(baseServicio.Id, "")).Should().HaveCount(4).And.OnlyHaveUniqueItems()
            .And.NotContain("Base").And.OnlyContain(n => n!.StartsWith('R'));
        (await RelatedNamesAsync(baseServicio.Id, "?take=6")).Should().BeEquivalentTo("R0", "R1", "R2", "R3", "R4", "R5");
        // radioKm is ignored when the base has no coordinates.
        (await RelatedNamesAsync(baseServicio.Id, "?take=10&radioKm=1")).Should().HaveCount(6);
    }

    [Fact]
    public async Task Related_UnknownInactiveDeletedAtOrSoftDeletedBase_ReturnsEmptyArray()
    {
        // The base must be readable by id (active, not deleted); otherwise there is nothing to relate to.
        var categoria = Categoria(NewTag());
        var softDeleted = Servicio("Gone", categoria.Id);
        softDeleted.IsDeleted = true;
        var deletedAt = Servicio("DeletedAt", categoria.Id);
        deletedAt.DeletedAt = DateTime.UtcNow;
        var inactive = Servicio("Inactive", categoria.Id);
        inactive.EsActivo = false;
        await _host.SeedAsync(categoria, softDeleted, deletedAt, inactive, Servicio("Candidate", categoria.Id));

        foreach (var id in new[] { Guid.NewGuid(), softDeleted.Id, deletedAt.Id, inactive.Id })
        {
            var response = await _host.Client.GetAsync($"{Route}/{id}/relacionados");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync()).Should().Be("[]");
        }
    }

    // ── POST /api/servicios ──────────────────────────────────

    [Fact]
    public async Task Post_Anonymous401_Viewer403_Moderador403()
    {
        const string body = """{"nombre":"Hostal","slug":"hostal"}""";
        (await _host.Client.PostAsync(Route, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Post, Route, UserRole.Viewer, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _host.SendAsync(HttpMethod.Post, Route, UserRole.Moderador, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Post_WithoutUbicacion_CreatesUbicacion_SanitizesDescripcion_StoresImages_Returns201WithLocation()
    {
        var tag = NewTag();
        var imageId = Guid.NewGuid();
        var body = JsonSerializer.Serialize(new
        {
            nombre = $"Hostal {tag}", slug = $"Hostal-{tag}", descripcion = "<p>Hola</p><script>alert(1)</script>",
            subcategoria = "Hostal", precioDesde = 10, precioHasta = 20, horarioAtencion = "8-18", esDestacado = false,
            whatsApp = "+591 700", telefono = "+591 3", direccion = "Calle", latitud = -18.1, longitud = -63.8,
            imagenes = new object[]
            {
                new { id = imageId, url = "https://img/a", publicId = "pa", orden = 1, esPrincipal = true },
                new { id = Guid.Empty, url = "https://img/b", orden = 0 },
            },
        });

        var response = await _host.SendAsync(HttpMethod.Post, Route, UserRole.Editor, body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal(ServicioProperties);
        var id = json.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().Should().EndWith($"/api/servicios/{id}");
        json.GetProperty("slug").GetString().Should().Be($"Hostal-{tag}");
        json.GetProperty("descripcion").GetString().Should().Be("<p>Hola</p>");
        json.GetProperty("latitud").GetDouble().Should().Be(-18.1);
        json.GetProperty("direccion").GetString().Should().Be("Calle");
        json.GetProperty("imagenes").EnumerateArray().Select(i => i.GetProperty("url").GetString())
            .Should().Equal("https://img/b", "https://img/a");
        // New images always get a server-generated id; the client id is ignored.
        json.GetProperty("imagenes")[1].GetProperty("id").GetGuid().Should().NotBe(imageId).And.NotBe(Guid.Empty);
        json.GetProperty("imagenes")[0].GetProperty("id").GetGuid().Should().NotBe(Guid.Empty);

        var ubicacionId = json.GetProperty("ubicacionId").GetGuid();
        var ubicacion = json.GetProperty("ubicacion");
        ubicacion.GetProperty("id").GetGuid().Should().Be(ubicacionId);
        ubicacion.GetProperty("nombre").GetString().Should().Be($"Ubicación de Hostal {tag}");
        ubicacion.GetProperty("latitud").ValueKind.Should().Be(JsonValueKind.Null);

        var stored = await _host.FindAsync(id);
        stored.CreatedBy.Should().Be("Editor@samaipata.test");
        stored.PrecioDesde.Should().Be(10m);
    }

    [Fact]
    public async Task Post_WithExistingUbicacion_CopiesItsCoordinates_UnknownUbicacionKeepsDtoCoordinates()
    {
        var tag = NewTag();
        var ubicacion = new Ubicacion { Id = Guid.NewGuid(), Nombre = $"U {tag}", Slug = $"u-{tag}", Latitud = -18.5, Longitud = -63.5 };
        await _host.SeedAsync(ubicacion);

        var linked = await ReadJsonAsync(await _host.SendAsync(HttpMethod.Post, Route, UserRole.JefeTransito, JsonSerializer.Serialize(
            new { nombre = $"Linked {tag}", slug = $"l-{tag}", ubicacionId = ubicacion.Id, latitud = 1.0, longitud = 2.0 })));
        linked.GetProperty("latitud").GetDouble().Should().Be(-18.5);
        linked.GetProperty("longitud").GetDouble().Should().Be(-63.5);
        linked.GetProperty("ubicacionId").GetGuid().Should().Be(ubicacion.Id);

        var unknownUbicacion = Guid.NewGuid();
        var unknown = await ReadJsonAsync(await _host.SendAsync(HttpMethod.Post, Route, UserRole.SuperAdmin, JsonSerializer.Serialize(
            new { nombre = $"Unknown {tag}", slug = $"x-{tag}", ubicacionId = unknownUbicacion, latitud = 1.0, longitud = 2.0 })));
        unknown.GetProperty("latitud").GetDouble().Should().Be(1.0);
        unknown.GetProperty("ubicacionId").GetGuid().Should().Be(unknownUbicacion);
        unknown.GetProperty("ubicacion").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Post_Inactive_Returns201WithLocation_AndTheCreatedServicio()
    {
        var slug = NewTag();
        var response = await _host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Inactivo", slug, esActivo = false }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal(ServicioProperties);
        var id = json.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().Should().EndWith($"/api/servicios/{id}");
        json.GetProperty("slug").GetString().Should().Be(slug);
        json.GetProperty("esActivo").GetBoolean().Should().BeFalse();
        // The public GET by id still hides it.
        (await _host.Client.GetAsync($"{Route}/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_DataAnnotationErrors_Return400ValidationProblemDetails()
    {
        var response = await _host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            """{"nombre":"ab","slug":"","latitud":100,"precioDesde":-1}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        errors.GetProperty("Nombre").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("El nombre debe tener al menos 3 caracteres");
        errors.GetProperty("Slug").EnumerateArray().Select(e => e.GetString()).Should().Equal("The Slug field is required.");
        errors.GetProperty("Latitud").EnumerateArray().Select(e => e.GetString()).Should().Equal("Latitud debe estar entre -90 y 90");
        errors.GetProperty("PrecioDesde").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("El precio mínimo no puede ser negativo");
    }

    [Fact]
    public async Task Post_DestacadosLimit_CountsOnlyActiveNotDeleted_Returns400ApiError()
    {
        using var host = new Host();
        var seeded = Enumerable.Range(0, 3).Select(i => Servicio($"D{i}", null)).ToList();
        foreach (var s in seeded) s.EsDestacado = true;
        var inactive = Servicio("Inactive", null);
        inactive.EsDestacado = true;
        inactive.EsActivo = false;
        var withDeletedAt = Servicio("DeletedAt", null);
        withDeletedAt.EsDestacado = true;
        withDeletedAt.DeletedAt = DateTime.UtcNow;
        await host.SeedAsync([.. seeded, inactive, withDeletedAt]);

        // Three active destacados: the inactive and the DeletedAt ones do not count.
        (await host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Cuarto", slug = "cuarto", esDestacado = true }))).StatusCode
            .Should().Be(HttpStatusCode.Created);

        var response = await host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Quinto", slug = "quinto", esDestacado = true }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await response.Content.ReadAsStringAsync()).Should()
            .Be("{\"code\":\"BAD_REQUEST\",\"message\":\"Límite de 4 servicios destacados alcanzado.\",\"details\":null}");

        // Not destacado, or an inactive destacado (it does not count): no limit.
        (await host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Normal", slug = "normal" }))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await host.SendAsync(HttpMethod.Post, Route, UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Oculto", slug = "oculto", esDestacado = true, esActivo = false })))
            .StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // ── PUT /api/servicios/{id} ──────────────────────────────

    [Fact]
    public async Task Put_Anonymous401_Viewer403_Unknown404_ValidatorRunsBeforeLookup()
    {
        var url = $"{Route}/{Guid.NewGuid()}";
        const string body = """{"nombre":"Hostal","slug":"hostal"}""";
        (await _host.Client.PutAsync(url, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Put, url, UserRole.Viewer, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var notFound = await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor, body);
        notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
        notFound.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        var invalid = await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor,
            """{"nombre":"Hostal","slug":"hostal","telefono":"(591) 700-1234"}""");
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        invalid.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await invalid.Content.ReadAsStringAsync()).Should()
            .Be("{\"errors\":{\"Telefono\":[\"El tel\\u00E9fono solo debe contener n\\u00FAmeros, espacios y el s\\u00EDmbolo \\u002B\"]}}");
    }

    [Fact]
    public async Task Put_ReplacesFieldsAndImages_DeletesOldImagesFromCloudinary_SwallowingFailures_Returns204()
    {
        var tag = NewTag();
        var ubicacion = new Ubicacion { Id = Guid.NewGuid(), Nombre = $"U {tag}", Slug = $"u-{tag}", Latitud = -18.7, Longitud = -63.7 };
        var servicio = Servicio($"Old {tag}", null);
        servicio.UbicacionId = Guid.NewGuid();
        servicio.Imagenes =
        [
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://old/1", PublicId = $"old1-{tag}" },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://old/2", PublicId = $"fail-{tag}" },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://old/3", PublicId = "" },
        ];
        await _host.SeedAsync(ubicacion, servicio);
        var newImage = Guid.NewGuid();

        var response = await _host.SendAsync(HttpMethod.Put, $"{Route}/{servicio.Id}", UserRole.Editor, JsonSerializer.Serialize(new
        {
            nombre = $"New {tag}", slug = $"new-{tag}", descripcion = "<b>x</b><img src=x onerror=alert(1)>",
            ubicacionId = ubicacion.Id, latitud = 1.0, longitud = 1.0, esActivo = true, telefono = "+591 4",
            imagenes = new[] { new { id = newImage, url = "https://new/1", publicId = "n1", orden = 3, esPrincipal = true } },
        }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _host.Cloudinary.DeletedFor(tag).Should().BeEquivalentTo($"old1-{tag}", $"fail-{tag}");

        var stored = await _host.FindAsync(servicio.Id);
        stored.Nombre.Should().Be($"New {tag}");
        stored.Slug.Should().Be($"new-{tag}");
        stored.Descripcion.Should().Be("<b>x</b><img src=\"x\">");
        stored.Latitud.Should().Be(-18.7);
        stored.UbicacionId.Should().Be(ubicacion.Id);
        stored.Telefono.Should().Be("+591 4");
        stored.UpdatedAt.Should().NotBeNull();
        var images = await _host.ImagesAsync(servicio.Id);
        images.Where(i => !i.IsDeleted).Select(i => (i.Url, i.Orden, i.EsPrincipal))
            .Should().Equal(("https://new/1", 3, true));
        images.Single(i => !i.IsDeleted).Id.Should().NotBe(newImage);
        images.Where(i => i.IsDeleted).Should().HaveCount(3).And.OnlyContain(i => i.DeletedAt != null);
    }

    [Fact]
    public async Task Put_WithoutUbicacion_ClearsIt_AndKeepsDtoCoordinates_WithoutCreatingOne()
    {
        var servicio = Servicio(NewTag(), null);
        servicio.UbicacionId = Guid.NewGuid();
        await _host.SeedAsync(servicio);

        var response = await _host.SendAsync(HttpMethod.Put, $"{Route}/{servicio.Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Sin ubicacion", slug = NewTag(), latitud = 2.5 }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = await _host.FindAsync(servicio.Id);
        stored.UbicacionId.Should().BeNull();
        stored.Latitud.Should().Be(2.5);
        stored.Longitud.Should().BeNull();
    }

    [Fact]
    public async Task Put_ResendingExistingImageIds_KeepsAndUpdatesThem_AddsNewOnes_RemovesTheRest()
    {
        var tag = NewTag();
        var keep = Guid.NewGuid();
        var replaced = Guid.NewGuid();
        var removed = Guid.NewGuid();
        var added = Guid.NewGuid();
        var servicio = Servicio(NewTag(), null);
        servicio.Imagenes =
        [
            new ServicioImagen { Id = keep, Url = "https://img/keep", PublicId = $"keep-{tag}", Orden = 0, EsPrincipal = true },
            new ServicioImagen { Id = replaced, Url = "https://img/old", PublicId = $"old-{tag}", Orden = 1 },
            new ServicioImagen { Id = removed, Url = "https://img/gone", PublicId = $"gone-{tag}", Orden = 2 },
        ];
        await _host.SeedAsync(servicio);

        var response = await _host.SendAsync(HttpMethod.Put, $"{Route}/{servicio.Id}", UserRole.Editor, JsonSerializer.Serialize(
            new
            {
                nombre = "Keep", slug = NewTag(),
                imagenes = new object[]
                {
                    new { id = keep, url = "https://img/keep", publicId = $"keep-{tag}", orden = 2, esPrincipal = false },
                    new { id = replaced, url = "https://img/new", publicId = $"new-{tag}", orden = 0, esPrincipal = true },
                    new { id = added, url = "https://img/added", publicId = $"added-{tag}", orden = 1, esPrincipal = false },
                },
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        // Removed images and the replaced asset of a kept image are deleted from Cloudinary; kept assets are not.
        _host.Cloudinary.DeletedFor(tag).Should().BeEquivalentTo($"gone-{tag}", $"old-{tag}");
        var images = await _host.ImagesAsync(servicio.Id);
        var current = images.Where(i => !i.IsDeleted).OrderBy(i => i.Orden).ToList();
        current.Select(i => (i.Url, i.PublicId, i.Orden, i.EsPrincipal))
            .Should().Equal(
                ("https://img/new", $"new-{tag}", 0, true),
                ("https://img/added", $"added-{tag}", 1, false),
                ("https://img/keep", $"keep-{tag}", 2, false));
        // Kept images keep their ids; the added one gets a server-generated id.
        current[0].Id.Should().Be(replaced);
        current[2].Id.Should().Be(keep);
        current[1].Id.Should().NotBe(added).And.NotBe(Guid.Empty);
        images.Where(i => i.IsDeleted).Select(i => i.Id).Should().Equal(removed);
    }

    [Fact]
    public async Task Put_ImageIdOfAnotherServicio_AddsACopyWithANewId_LeavesTheOtherServicioUntouched()
    {
        var tag = NewTag();
        var foreignId = Guid.NewGuid();
        var other = Servicio(NewTag(), null);
        other.Imagenes = [new ServicioImagen { Id = foreignId, Url = "https://img/other", PublicId = $"other-{tag}", Orden = 0 }];
        var servicio = Servicio(NewTag(), null);
        await _host.SeedAsync(other, servicio);

        var response = await _host.SendAsync(HttpMethod.Put, $"{Route}/{servicio.Id}", UserRole.Editor, JsonSerializer.Serialize(
            new
            {
                nombre = "Copia", slug = NewTag(),
                imagenes = new object[] { new { id = foreignId, url = "https://img/other", publicId = $"other-{tag}", orden = 0, esPrincipal = true } },
            }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _host.Cloudinary.DeletedFor(tag).Should().BeEmpty();
        var mine = await _host.ImagesAsync(servicio.Id);
        mine.Should().ContainSingle().Which.Should().Match<ServicioImagen>(i =>
            i.Id != foreignId && i.Url == "https://img/other" && !i.IsDeleted);
        (await _host.ImagesAsync(other.Id)).Should().ContainSingle().Which.Should().Match<ServicioImagen>(i =>
            i.Id == foreignId && i.ServicioId == other.Id && !i.IsDeleted);
    }

    [Fact]
    public async Task Put_DestacadosLimit_OnlyWhenBecomingAnActiveDestacado_ExcludingSelf()
    {
        using var host = new Host();
        var destacados = Enumerable.Range(0, 4).Select(i => Servicio($"D{i}", null)).ToList();
        foreach (var s in destacados) s.EsDestacado = true;
        var normal = Servicio("Normal", null);
        var inactiveDestacado = Servicio("Hidden", null);
        inactiveDestacado.EsDestacado = true;
        inactiveDestacado.EsActivo = false;
        await host.SeedAsync([.. destacados, normal, inactiveDestacado]);

        // Reactivating an inactive destacado makes it count, so the limit applies.
        var reactivate = await host.SendAsync(HttpMethod.Put, $"{Route}/{inactiveDestacado.Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Hidden", slug = "hidden", esDestacado = true, esActivo = true }));
        reactivate.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        // Staying inactive does not.
        (await host.SendAsync(HttpMethod.Put, $"{Route}/{inactiveDestacado.Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Hidden", slug = "hidden", esDestacado = true, esActivo = false })))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var turnOn = await host.SendAsync(HttpMethod.Put, $"{Route}/{normal.Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Normal", slug = "normal", esDestacado = true }));
        turnOn.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await turnOn.Content.ReadAsStringAsync()).Should()
            .Be("{\"code\":\"BAD_REQUEST\",\"message\":\"Límite de 4 servicios destacados alcanzado.\",\"details\":null}");

        var stayOn = await host.SendAsync(HttpMethod.Put, $"{Route}/{destacados[0].Id}", UserRole.Editor,
            JsonSerializer.Serialize(new { nombre = "Destacado 0", slug = "d0", esDestacado = true }));
        stayOn.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── DELETE /api/servicios/{id} ───────────────────────────

    [Fact]
    public async Task Delete_SuperAdminOnly_SoftDeletesWithImages_KeepsCloudinaryAssets_SecondDeleteIs404()
    {
        var tag = NewTag();
        var servicio = Servicio(tag, null);
        servicio.Imagenes =
        [
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://d/1", PublicId = $"d1-{tag}" },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://d/2", PublicId = $"fail-{tag}" },
            new ServicioImagen { Id = Guid.NewGuid(), Url = "https://d/3" },
        ];
        await _host.SeedAsync(servicio);
        var url = $"{Route}/{servicio.Id}";

        (await _host.Client.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Delete, url, UserRole.Editor, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var response = await _host.SendAsync(HttpMethod.Delete, url, UserRole.SuperAdmin, null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        // Soft delete keeps the assets so a restore brings back working images.
        _host.Cloudinary.DeletedFor(tag).Should().BeEmpty();
        var stored = await _host.FindAsync(servicio.Id);
        stored.IsDeleted.Should().BeTrue();
        stored.DeletedAt.Should().NotBeNull();
        (await _host.ImagesAsync(servicio.Id)).Should().HaveCount(3).And.OnlyContain(i => i.IsDeleted);

        var again = await _host.SendAsync(HttpMethod.Delete, url, UserRole.SuperAdmin, null);
        again.StatusCode.Should().Be(HttpStatusCode.NotFound);
        again.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    // ── GET /api/servicios/{id}/deleted ──────────────────────

    [Fact]
    public async Task Deleted_SuperAdminOnly_ListsSoftDeletedIgnoringRouteId_WithTheirDeletedImages()
    {
        var tag = NewTag();
        var deleted = Servicio($"Gone {tag}", null);
        deleted.IsDeleted = true;
        deleted.EsActivo = false;
        deleted.Imagenes = [new ServicioImagen { Id = Guid.NewGuid(), Url = "https://gone", IsDeleted = true }];
        await _host.SeedAsync(deleted, Servicio($"Alive {tag}", null));
        var url = $"{Route}/{Guid.NewGuid()}/deleted";

        (await _host.Client.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Get, url, UserRole.Editor, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var response = await _host.SendAsync(HttpMethod.Get, url, UserRole.SuperAdmin, null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl.Should().BeNull();
        var items = (await ReadJsonAsync(response)).EnumerateArray()
            .Where(i => i.GetProperty("nombre").GetString()!.EndsWith(tag, StringComparison.Ordinal)).ToList();
        items.Should().ContainSingle();
        PropertyNames(items[0]).Should().Equal(ServicioProperties);
        items[0].GetProperty("nombre").GetString().Should().Be($"Gone {tag}");
        items[0].GetProperty("esActivo").GetBoolean().Should().BeFalse();
        items[0].GetProperty("imagenes").GetArrayLength().Should().Be(1);
    }

    // ── PUT /api/servicios/{id}/restore ──────────────────────

    [Fact]
    public async Task Restore_SuperAdminOnly_RestoresServicioAndTheImagesDeletedWithIt_UnknownOrActiveIs404ApiError()
    {
        var deleted = Servicio(NewTag(), null);
        var withServicio = Guid.NewGuid();
        var removedEarlier = Guid.NewGuid();
        deleted.Imagenes =
        [
            new ServicioImagen { Id = withServicio, Url = "https://r" },
            // Removed by an earlier update: it stays deleted.
            new ServicioImagen { Id = removedEarlier, Url = "https://old", IsDeleted = true, DeletedAt = DateTime.UtcNow.AddDays(-1) },
        ];
        var active = Servicio(NewTag(), null);
        await _host.SeedAsync(deleted, active);
        (await _host.SendAsync(HttpMethod.Delete, $"{Route}/{deleted.Id}", UserRole.SuperAdmin, null))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var url = $"{Route}/{deleted.Id}/restore";

        (await _host.Client.PutAsync(url, null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await _host.SendAsync(HttpMethod.Put, url, UserRole.SuperAdmin, null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var stored = await _host.FindAsync(deleted.Id);
        stored.IsDeleted.Should().BeFalse();
        stored.DeletedAt.Should().BeNull();
        (await _host.ImagesAsync(deleted.Id)).ToDictionary(i => i.Id, i => (i.IsDeleted, i.DeletedAt == null))
            .Should().BeEquivalentTo(new Dictionary<Guid, (bool, bool)>
            {
                [withServicio] = (false, true),
                [removedEarlier] = (true, false),
            });

        foreach (var id in new[] { active.Id, Guid.NewGuid() })
        {
            var notFound = await _host.SendAsync(HttpMethod.Put, $"{Route}/{id}/restore", UserRole.SuperAdmin, null);
            notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await notFound.Content.ReadAsStringAsync()).Should()
                .Be("{\"code\":\"NOT_FOUND\",\"message\":\"Servicio eliminado no encontrado.\",\"details\":null}");
        }
    }

    // ── PUT /api/servicios/{id}/imagenes/reordenar ───────────

    [Fact]
    public async Task Reorder_EditorOrAbove_UpdatesThatServiciosImages_UnknownServicioOrImageIs404_ChangingNothing()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        var servicio = Servicio(NewTag(), null);
        servicio.Imagenes = [new ServicioImagen { Id = a, Url = "a", Orden = 0 }, new ServicioImagen { Id = b, Url = "b", Orden = 1 }];
        var other = Servicio(NewTag(), null);
        other.Imagenes = [new ServicioImagen { Id = foreign, Url = "f", Orden = 0 }];
        await _host.SeedAsync(servicio, other);
        var url = $"{Route}/{servicio.Id}/imagenes/reordenar";
        var body = JsonSerializer.Serialize(new[] { new { id = a, orden = 5 }, new { id = b, orden = 2 } });

        (await _host.Client.PutAsync(url, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _host.SendAsync(HttpMethod.Put, url, UserRole.Viewer, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // An image of another servicio or an unknown image id: 404 and nothing changes.
        foreach (var bad in new[] { foreign, Guid.NewGuid() })
        {
            var badBody = JsonSerializer.Serialize(new[] { new { id = a, orden = 7 }, new { id = bad, orden = 9 } });
            var notFound = await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor, badBody);
            notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
            notFound.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        }
        (await _host.ImagesAsync(servicio.Id)).ToDictionary(i => i.Id, i => i.Orden)
            .Should().BeEquivalentTo(new Dictionary<Guid, int> { [a] = 0, [b] = 1 });
        (await _host.ImagesAsync(other.Id)).Single().Orden.Should().Be(0);

        (await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor, body)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _host.ImagesAsync(servicio.Id)).ToDictionary(i => i.Id, i => i.Orden)
            .Should().BeEquivalentTo(new Dictionary<Guid, int> { [a] = 5, [b] = 2 });

        // Unknown servicio: 404, even with an empty list; an empty list for a known servicio changes nothing.
        foreach (var unknownBody in new[] { body, "[]" })
            (await _host.SendAsync(HttpMethod.Put, $"{Route}/{Guid.NewGuid()}/imagenes/reordenar", UserRole.Editor, unknownBody))
                .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _host.SendAsync(HttpMethod.Put, url, UserRole.Editor, "[]")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── Inactive servicios by caller role (list and GET by id) ──

    public static TheoryData<UserRole?> PublicReaders => new() { null, UserRole.Viewer, UserRole.Moderador };

    public static TheoryData<UserRole?> EditorReaders => new() { UserRole.Editor, UserRole.SuperAdmin, UserRole.JefeTransito };

    [Theory]
    [MemberData(nameof(PublicReaders))]
    public async Task List_AnonymousViewerModerador_HideInactive_AndStayPubliclyCacheable(UserRole? role)
    {
        var (categoria, _) = await SeedInactiveVisibilityAsync();

        var response = await GetAsAsync($"{Route}?categoria={categoria.Slug}", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        response.Headers.Vary.Should().Contain(["Authorization", "Cookie"]);
        Names(await ReadJsonAsync(response)).Should().Equal("Activo");
    }

    [Theory]
    [MemberData(nameof(EditorReaders))]
    public async Task List_EditorOrAbove_IncludesInactive_ExcludesDeleted_AndIsNeverShareCached(UserRole? role)
    {
        var (categoria, _) = await SeedInactiveVisibilityAsync();

        var response = await GetAsAsync($"{Route}?categoria={categoria.Slug}", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("no-store, private");
        response.Headers.Vary.Should().Contain(["Authorization", "Cookie"]);
        Names(await ReadJsonAsync(response)).Should().Equal("Activo", "Inactivo");
    }

    [Fact]
    public async Task List_Editor_WithInactive_KeepsDestacadosFirst_FiltersAndPaging()
    {
        var tag = NewTag();
        var categoria = Categoria(tag);
        var inactiveDestacado = Servicio("Zeta", categoria.Id);
        inactiveDestacado.EsActivo = false;
        inactiveDestacado.EsDestacado = true;
        var inactiveHostal = Servicio("Beta", categoria.Id);
        inactiveHostal.EsActivo = false;
        inactiveHostal.Subcategoria = "Hostal";
        await _host.SeedAsync(categoria, inactiveDestacado, inactiveHostal, Servicio("Alfa", categoria.Id));
        var url = $"{Route}?categoria={categoria.Slug}";

        Names(await ReadJsonAsync(await GetAsAsync(url, UserRole.Editor))).Should().Equal("Zeta", "Alfa", "Beta");

        var page2 = await ReadJsonAsync(await GetAsAsync($"{url}&page=2&pageSize=1", UserRole.Editor));
        Names(page2).Should().Equal("Alfa");
        page2.GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(3);

        Names(await ReadJsonAsync(await GetAsAsync($"{url}&destacados=true", UserRole.Editor))).Should().Equal("Zeta");
        Names(await ReadJsonAsync(await GetAsAsync($"{url}&subcategoria=Hostal", UserRole.Editor))).Should().Equal("Beta");
    }

    [Theory]
    [MemberData(nameof(PublicReaders))]
    public async Task GetById_AnonymousViewerModerador_Inactive_Returns404ProblemDetails(UserRole? role)
    {
        var (_, rows) = await SeedInactiveVisibilityAsync();

        var active = await GetAsAsync($"{Route}/{rows.Active.Id}", role);
        active.StatusCode.Should().Be(HttpStatusCode.OK);
        active.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        active.Headers.Vary.Should().Contain(["Authorization", "Cookie"]);

        var inactive = await GetAsAsync($"{Route}/{rows.Inactive.Id}", role);
        inactive.StatusCode.Should().Be(HttpStatusCode.NotFound);
        inactive.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Theory]
    [MemberData(nameof(EditorReaders))]
    public async Task GetById_EditorOrAbove_ReturnsInactive_NotDeleted_AndIsNeverShareCached(UserRole? role)
    {
        var (_, rows) = await SeedInactiveVisibilityAsync();

        var inactive = await GetAsAsync($"{Route}/{rows.Inactive.Id}", role);
        inactive.StatusCode.Should().Be(HttpStatusCode.OK);
        inactive.Headers.CacheControl!.ToString().Should().Be("no-store, private");
        var json = await ReadJsonAsync(inactive);
        json.GetProperty("id").GetGuid().Should().Be(rows.Inactive.Id);
        json.GetProperty("esActivo").GetBoolean().Should().BeFalse();

        foreach (var id in new[] { rows.DeletedAt.Id, rows.SoftDeleted.Id, Guid.NewGuid() })
        {
            var notFound = await GetAsAsync($"{Route}/{id}", role);
            notFound.StatusCode.Should().Be(HttpStatusCode.NotFound);
            notFound.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
            notFound.Headers.CacheControl!.ToString().Should().Be("no-store, private");
        }
    }

    [Fact]
    public async Task SlugAndRelated_Editor_StayActiveOnly()
    {
        var (_, rows) = await SeedInactiveVisibilityAsync();

        (await GetAsAsync($"{Route}/slug/{rows.Inactive.Slug}", UserRole.Editor)).StatusCode
            .Should().Be(HttpStatusCode.NotFound);

        var related = await GetAsAsync($"{Route}/{rows.Active.Id}/relacionados", UserRole.SuperAdmin);
        (await related.Content.ReadAsStringAsync()).Should().Be("[]");
        var relatedOfInactive = await GetAsAsync($"{Route}/{rows.Inactive.Id}/relacionados", UserRole.SuperAdmin);
        (await relatedOfInactive.Content.ReadAsStringAsync()).Should().Be("[]");
    }

    private sealed record VisibilityRows(Servicio Active, Servicio Inactive, Servicio DeletedAt, Servicio SoftDeleted);

    /// <summary>Seeds one active, one inactive, one DeletedAt and one soft-deleted servicio in a fresh categoria.</summary>
    private async Task<(Categoria Categoria, VisibilityRows Rows)> SeedInactiveVisibilityAsync()
    {
        var categoria = Categoria(NewTag());
        var rows = new VisibilityRows(
            Servicio("Activo", categoria.Id), Servicio("Inactivo", categoria.Id),
            Servicio("DeletedAt", categoria.Id), Servicio("Borrado", categoria.Id));
        rows.Inactive.EsActivo = false;
        rows.DeletedAt.DeletedAt = DateTime.UtcNow;
        rows.SoftDeleted.IsDeleted = true;
        await _host.SeedAsync(categoria, rows.Active, rows.Inactive, rows.DeletedAt, rows.SoftDeleted);
        return (categoria, rows);
    }

    private Task<HttpResponseMessage> GetAsAsync(string url, UserRole? role) =>
        role is { } r ? _host.SendAsync(HttpMethod.Get, url, r, null) : _host.Client.GetAsync(url);

    private static List<string?> Names(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("nombre").GetString()).ToList();

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"sv{Guid.NewGuid():N}"[..14];

    private static Categoria Categoria(string tag) =>
        new() { Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"c-{tag}", Tipo = "Servicio" };

    private static Servicio Servicio(string nombre, Guid? categoriaId) =>
        new() { Id = Guid.NewGuid(), Nombre = nombre, Slug = $"s-{Guid.NewGuid():N}", CategoriaId = categoriaId };

    private static Servicio At(string nombre, Guid categoriaId, double lat, double lng)
    {
        var servicio = Servicio(nombre, categoriaId);
        servicio.Latitud = lat;
        servicio.Longitud = lng;
        return servicio;
    }

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    private async Task<JsonElement> JsonAsync(string url)
    {
        var response = await _host.Client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    private async Task<List<JsonElement>> ItemsAsync(string url) =>
        (await JsonAsync(url)).GetProperty("items").EnumerateArray().ToList();

    private async Task<List<string?>> NamesAsync(string url) =>
        (await ItemsAsync(url)).Select(i => i.GetProperty("nombre").GetString()).ToList();

    private async Task<List<string?>> RelatedNamesAsync(Guid id, string query) =>
        (await JsonAsync($"{Route}/{id}/relacionados{query}")).EnumerateArray()
            .Select(i => i.GetProperty("nombre").GetString()).ToList();

    /// <summary>Records Cloudinary deletions; public ids starting with "fail-" throw like a failing upstream.</summary>
    public sealed class RecordingCloudinary : ICloudinaryService
    {
        private readonly ConcurrentQueue<string> _deleted = new();

        public IReadOnlyList<string> DeletedFor(string tag) => _deleted.Where(p => p.EndsWith(tag, StringComparison.Ordinal)).ToList();

        public Task<bool> DeleteImageAsync(string publicId)
        {
            _deleted.Enqueue(publicId);
            if (publicId.StartsWith("fail-", StringComparison.Ordinal))
                throw new InvalidOperationException("Cloudinary down");
            return Task.FromResult(true);
        }

        public Task<(string Url, string PublicId)> UploadImageAsync(Stream imageStream, string fileName, string folder) => throw new NotSupportedException();
        public Task<List<(string Url, string PublicId)>> UploadImagesAsync(IEnumerable<(Stream Stream, string FileName)> images, string folder) => throw new NotSupportedException();
        public string GetOptimizedUrl(string publicId, int? width = null, int? height = null, string quality = "auto", string format = "webp") => throw new NotSupportedException();
        public string GetSecureUrl(string publicId) => throw new NotSupportedException();
        public MediaSignatureResponse GenerateSignature() => throw new NotSupportedException();
        public Task<SearchResponse> SearchImagesAsync(string? folder = null, int maxResults = 20, string? nextCursor = null) => throw new NotSupportedException();
        public Task<List<string>> ListFoldersAsync() => throw new NotSupportedException();
        public Task<bool> CreateFolderAsync(string path) => throw new NotSupportedException();
        public Task<bool> MoveAssetAsync(string fromPublicId, string toPublicId) => throw new NotSupportedException();
        public Task<List<string>> GetAssetTagsAsync(string publicId) => throw new NotSupportedException();
        public Task<bool> AddTagsAsync(string publicId, IEnumerable<string> tags) => throw new NotSupportedException();
        public Task<bool> RemoveTagsAsync(string publicId, IEnumerable<string> tags) => throw new NotSupportedException();
        public Task<List<string>> GetAllTagsAsync() => throw new NotSupportedException();
    }

    /// <summary>In-process API host with EF InMemory and a recording Cloudinary fake (never the real service).</summary>
    public sealed class Host : IDisposable
    {
        private readonly SamaipataApiFactory _factory = new();
        private readonly WebApplicationFactory<Program> _app;

        public Host()
        {
            _app = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICloudinaryService>();
                services.AddSingleton<ICloudinaryService>(Cloudinary);
            }));
            Client = _app.CreateClient();
        }

        public RecordingCloudinary Cloudinary { get; } = new();

        public HttpClient Client { get; }

        public async Task SeedAsync(params object[] entities)
        {
            using var scope = _app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AddRange(entities);
            await db.SaveChangesAsync();
        }

        public async Task<Servicio> FindAsync(Guid id)
        {
            using var scope = _app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.Servicios.IgnoreQueryFilters().AsNoTracking().SingleAsync(s => s.Id == id);
        }

        public async Task<List<ServicioImagen>> ImagesAsync(Guid servicioId)
        {
            using var scope = _app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.ServicioImagenes.IgnoreQueryFilters().AsNoTracking().Where(i => i.ServicioId == servicioId).ToListAsync();
        }

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role, string? body)
        {
            string token;
            using (var scope = _app.Services.CreateScope())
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
            return await Client.SendAsync(request);
        }

        public void Dispose()
        {
            Client.Dispose();
            _app.Dispose();
            _factory.Dispose();
        }
    }
}
