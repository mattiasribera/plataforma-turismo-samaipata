using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes GET /api/offline/bundle/{zona} over the real HTTP pipeline: anonymous access, zone matching
/// (name or location name, case-insensitive; "todas" returns everything), active/not-deleted filters, the alert
/// list (matched by zonaAfectada like names; alerts without a zone are in every zone), image precache list, mapping fallbacks, JSON property order and the 404 ApiError.
/// Written against the pre-refactor OfflineService; the expected values must not change when the vertical moves
/// to Application handlers.
/// </summary>
public sealed class OfflineEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] BundleProperties =
        ["zona", "generadoEn", "version", "atractivos", "servicios", "alertas", "imagenesPrecache"];
    private static readonly string[] AtractivoProperties =
        ["id", "nombre", "slug", "descripcion", "descripcionLarga", "imagenes", "imagenUrl", "galeria", "ubicacion",
         "categoria", "categoriaId", "ubicacionId", "direccion", "whatsApp", "atractivoEtiquetas", "precioAproximado",
         "dificultad", "esPatrimonio", "esDestacado", "esActivo", "latitud", "longitud", "mejorEpoca", "notaCierre",
         "diasAbiertoDeserializado"];
    private static readonly string[] ImagenProperties = ["id", "url", "publicId", "orden", "esPrincipal"];
    private static readonly string[] UbicacionProperties =
        ["id", "nombre", "slug", "latitud", "longitud", "direccion", "createdAt", "updatedAt"];
    private static readonly string[] CategoriaProperties =
        ["id", "nombre", "slug", "tipo", "icono", "color", "ordenDisplay", "esActiva"];
    private static readonly string[] ServicioProperties =
        ["id", "nombre", "slug", "descripcion", "subcategoria", "ubicacionId", "categoriaId", "imagenes", "ubicacion",
         "categoria", "categoriaNombre", "precioDesde", "precioHasta", "horarioAtencion", "esActivo", "direccion",
         "whatsApp", "telefono", "latitud", "longitud", "esDestacado"];
    private static readonly string[] UbicacionSlimProperties = ["id", "nombre", "latitud", "longitud", "direccion"];
    private static readonly string[] CategoriaSlimProperties = ["id", "nombre", "slug"];
    private static readonly string[] AlertaProperties =
        ["id", "titulo", "descripcion", "tipo", "tipoValor", "severidad", "severidadValor", "zonaAfectada",
         "fechaInicio", "fechaFin", "activa", "creadaPor", "createdAt"];

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public OfflineEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Bundle_UnknownZona_Returns404ApiError_EvenWithAlertsOfOtherZonasAndGlobalAlerts()
    {
        var tag = NewTag();
        await SeedAsync(
            Alerta($"Otra {tag}", SeveridadAlerta.Critica, DateTime.UtcNow, zona: $"Ruta {tag}"),
            Alerta($"Global {tag}", SeveridadAlerta.Info, DateTime.UtcNow, zona: null));

        var response = await _client.GetAsync("/api/offline/bundle/zzNoExiste");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should()
            .Be("{\"code\":\"NOT_FOUND\",\"message\":\"No se encontraron datos para la zona 'zzNoExiste'.\",\"details\":null}");
    }

    [Fact]
    public async Task Bundle_MatchesZonaByNameOrUbicacion_CaseInsensitive_FiltersInactiveAndDeleted()
    {
        var tag = NewTag();
        var ubicacion = new Ubicacion { Id = Guid.NewGuid(), Nombre = $"Barrio {tag}", Slug = $"u-{tag}" };
        var otraUbicacion = new Ubicacion { Id = Guid.NewGuid(), Nombre = "Otra", Slug = $"o-{tag}" };
        await SeedAsync(ubicacion, otraUbicacion,
            Atractivo($"Mirador {tag.ToUpperInvariant()}"),
            Atractivo("Por ubicacion", ubicacionId: ubicacion.Id),
            Atractivo("Sin relacion", ubicacionId: otraUbicacion.Id),
            Atractivo($"Inactivo {tag}", esActivo: false),
            Atractivo($"DeletedAt {tag}", deletedAt: DateTime.UtcNow),
            Servicio($"Hostal {tag}"),
            Servicio("Servicio por ubicacion", ubicacionId: ubicacion.Id),
            Servicio($"Inactivo {tag}", esActivo: false));

        var root = await GetBundleAsync(tag);

        root.GetProperty("zona").GetString().Should().Be(tag);
        Names(root, "atractivos").Should().BeEquivalentTo($"Mirador {tag.ToUpperInvariant()}", "Por ubicacion");
        Names(root, "servicios").Should().BeEquivalentTo($"Hostal {tag}", "Servicio por ubicacion");
    }

    [Fact]
    public async Task Bundle_Todas_IsCaseInsensitive_EchoesZona_AndReturnsEveryActiveRow()
    {
        var tag = NewTag();
        await SeedAsync(Atractivo($"A {tag}"), Servicio($"S {tag}"), Atractivo($"Off {tag}", esActivo: false));

        var root = await GetBundleAsync("TODAS");

        PropertyNames(root).Should().Equal(BundleProperties);
        root.GetProperty("zona").GetString().Should().Be("TODAS");
        root.GetProperty("version").GetInt32().Should().Be(1);
        root.GetProperty("generadoEn").GetDateTime().ToUniversalTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        Names(root, "atractivos").Should().Contain($"A {tag}").And.NotContain($"Off {tag}");
        Names(root, "servicios").Should().Contain($"S {tag}");
    }

    [Fact]
    public async Task Bundle_MapsAtractivo_WithFallbacksImagesTagsAndSchedule()
    {
        var tag = NewTag();
        var ubicacion = new Ubicacion
        {
            Id = Guid.NewGuid(), Nombre = "Centro", Slug = $"c-{tag}", Latitud = -18.1, Longitud = -63.8, Direccion = "Plaza",
        };
        var categoria = new Categoria
        {
            Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"cat-{tag}", Tipo = "Atractivo", Icono = "i", Color = "#fff",
            OrdenDisplay = 3,
        };
        var etiqueta = new Etiqueta { Nombre = $"Tag {tag}", Slug = $"t-{tag}" };
        var withAll = Atractivo($"Full {tag}", ubicacionId: ubicacion.Id, categoriaId: categoria.Id);
        withAll.Descripcion = "desc";
        withAll.DescripcionLarga = "larga";
        withAll.WhatsApp = "591";
        withAll.PrecioAproximado = 12.5m;
        withAll.Dificultad = "Media";
        withAll.EsPatrimonio = true;
        withAll.EsDestacado = true;
        withAll.MejorEpoca = "Invierno";
        withAll.NotaCierre = "Cerrado lunes";
        withAll.DiasAbiertoJson = "[\"Lunes\",\"Martes\"]";
        withAll.Imagenes =
        [
            new AtractivoImagen { Id = Guid.NewGuid(), Url = $"https://img/{tag}/2", Orden = 2 },
            new AtractivoImagen { Id = Guid.NewGuid(), Url = $"https://img/{tag}/1", PublicId = "p1", Orden = 1, EsPrincipal = true },
        ];
        var bare = Atractivo($"Bare {tag}");
        bare.Direccion = "Propia";
        bare.Latitud = 1.5;
        bare.DiasAbiertoJson = "not json";
        await SeedAsync(ubicacion, categoria, etiqueta, withAll, bare);
        await SeedAsync(new AtractivoEtiqueta { AtractivoId = withAll.Id, EtiquetaId = etiqueta.Id });

        var root = await GetBundleAsync(tag);
        var atractivos = root.GetProperty("atractivos").EnumerateArray().ToDictionary(a => a.GetProperty("nombre").GetString()!);

        var full = atractivos[$"Full {tag}"];
        PropertyNames(full).Should().Equal(AtractivoProperties);
        full.GetProperty("id").GetGuid().Should().Be(withAll.Id);
        full.GetProperty("descripcion").GetString().Should().Be("desc");
        full.GetProperty("descripcionLarga").GetString().Should().Be("larga");
        full.GetProperty("imagenes").EnumerateArray().Select(i => i.GetProperty("orden").GetInt32()).Should().Equal(1, 2);
        PropertyNames(full.GetProperty("imagenes")[0]).Should().Equal(ImagenProperties);
        full.GetProperty("imagenes")[0].GetProperty("publicId").GetString().Should().Be("p1");
        full.GetProperty("imagenes")[0].GetProperty("esPrincipal").GetBoolean().Should().BeTrue();
        // Flat image fields are never filled by the offline bundle.
        full.GetProperty("imagenUrl").GetString().Should().Be(string.Empty);
        full.GetProperty("galeria").GetArrayLength().Should().Be(0);
        PropertyNames(full.GetProperty("ubicacion")).Should().Equal(UbicacionProperties);
        full.GetProperty("ubicacion").GetProperty("slug").GetString().Should().Be($"c-{tag}");
        PropertyNames(full.GetProperty("categoria")).Should().Equal(CategoriaProperties);
        full.GetProperty("categoria").GetProperty("ordenDisplay").GetInt32().Should().Be(3);
        full.GetProperty("categoriaId").GetGuid().Should().Be(categoria.Id);
        full.GetProperty("ubicacionId").GetGuid().Should().Be(ubicacion.Id);
        full.GetProperty("direccion").GetString().Should().Be("Plaza");
        full.GetProperty("latitud").GetDouble().Should().Be(-18.1);
        full.GetProperty("longitud").GetDouble().Should().Be(-63.8);
        full.GetProperty("whatsApp").GetString().Should().Be("591");
        full.GetProperty("atractivoEtiquetas").EnumerateArray().Select(e => e.GetString()).Should().Equal($"Tag {tag}");
        full.GetProperty("precioAproximado").GetDecimal().Should().Be(12.5m);
        full.GetProperty("dificultad").GetString().Should().Be("Media");
        full.GetProperty("esPatrimonio").GetBoolean().Should().BeTrue();
        full.GetProperty("esDestacado").GetBoolean().Should().BeTrue();
        full.GetProperty("esActivo").GetBoolean().Should().BeTrue();
        full.GetProperty("mejorEpoca").GetString().Should().Be("Invierno");
        full.GetProperty("notaCierre").GetString().Should().Be("Cerrado lunes");
        full.GetProperty("diasAbiertoDeserializado").EnumerateArray().Select(e => e.GetString()).Should().Equal("Lunes", "Martes");

        var b = atractivos[$"Bare {tag}"];
        b.GetProperty("ubicacion").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("categoria").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("direccion").GetString().Should().Be("Propia");
        b.GetProperty("latitud").GetDouble().Should().Be(1.5);
        b.GetProperty("longitud").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("imagenes").GetArrayLength().Should().Be(0);
        b.GetProperty("atractivoEtiquetas").GetArrayLength().Should().Be(0);
        b.GetProperty("diasAbiertoDeserializado").ValueKind.Should().Be(JsonValueKind.Null);

        root.GetProperty("imagenesPrecache").EnumerateArray().Select(e => e.GetString())
            .Should().BeEquivalentTo($"https://img/{tag}/2", $"https://img/{tag}/1");
    }

    [Fact]
    public async Task Bundle_MapsServicio_WithSlimDtosAndFallbacks_AndDistinctPrecache()
    {
        var tag = NewTag();
        var ubicacion = new Ubicacion
        {
            Id = Guid.NewGuid(), Nombre = "Sur", Slug = $"s-{tag}", Latitud = -18.2, Longitud = -63.9, Direccion = "Calle 1",
        };
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = $"Hospedaje {tag}", Slug = $"h-{tag}", Tipo = "Servicio" };
        var full = Servicio($"Full {tag}", ubicacionId: ubicacion.Id, categoriaId: categoria.Id);
        full.Subcategoria = "Hostal";
        full.PrecioDesde = 10m;
        full.PrecioHasta = 20m;
        full.HorarioAtencion = "8-18";
        full.WhatsApp = "591";
        full.Telefono = "333";
        full.EsDestacado = true;
        full.Imagenes = [new ServicioImagen { Id = Guid.NewGuid(), Url = $"https://img/{tag}/shared", Orden = 0 }];
        var bare = Servicio($"Bare {tag}");
        bare.Imagenes = [new ServicioImagen { Id = Guid.NewGuid(), Url = $"https://img/{tag}/shared", Orden = 0 }];
        await SeedAsync(ubicacion, categoria, full, bare);

        var root = await GetBundleAsync(tag);
        var servicios = root.GetProperty("servicios").EnumerateArray().ToDictionary(s => s.GetProperty("nombre").GetString()!);

        var f = servicios[$"Full {tag}"];
        PropertyNames(f).Should().Equal(ServicioProperties);
        f.GetProperty("descripcion").GetString().Should().Be(string.Empty);
        f.GetProperty("subcategoria").GetString().Should().Be("Hostal");
        PropertyNames(f.GetProperty("ubicacion")).Should().Equal(UbicacionSlimProperties);
        PropertyNames(f.GetProperty("categoria")).Should().Equal(CategoriaSlimProperties);
        f.GetProperty("categoriaNombre").GetString().Should().Be($"Hospedaje {tag}");
        f.GetProperty("precioDesde").GetDecimal().Should().Be(10m);
        f.GetProperty("precioHasta").GetDecimal().Should().Be(20m);
        f.GetProperty("horarioAtencion").GetString().Should().Be("8-18");
        f.GetProperty("direccion").GetString().Should().Be("Calle 1");
        f.GetProperty("telefono").GetString().Should().Be("333");
        f.GetProperty("latitud").GetDouble().Should().Be(-18.2);
        f.GetProperty("longitud").GetDouble().Should().Be(-63.9);
        f.GetProperty("esDestacado").GetBoolean().Should().BeTrue();

        var b = servicios[$"Bare {tag}"];
        b.GetProperty("ubicacion").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("categoria").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("categoriaNombre").ValueKind.Should().Be(JsonValueKind.Null);
        b.GetProperty("direccion").ValueKind.Should().Be(JsonValueKind.Null);

        root.GetProperty("imagenesPrecache").EnumerateArray().Select(e => e.GetString())
            .Should().Equal($"https://img/{tag}/shared");
    }

    [Fact]
    public async Task Bundle_Alertas_AreActiveAndCurrent_OrderedBySeverityThenNewest_AndFilteredByZona()
    {
        var tag = NewTag();
        var zona = $"Ruta {tag.ToUpperInvariant()} km 3";
        var t0 = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        var critica = Alerta($"Critica {tag}", SeveridadAlerta.Critica, t0, zona: zona);
        var infoNueva = Alerta($"InfoNueva {tag}", SeveridadAlerta.Info, t0, fechaFin: DateTime.UtcNow.AddDays(1), zona: zona);
        var infoVieja = Alerta($"InfoVieja {tag}", SeveridadAlerta.Info, t0, zona: zona);
        // SaveChanges stamps CreatedAt with the current time, so the insertion order defines "newest".
        await SeedAsync(infoVieja, critica,
            Alerta($"Inactiva {tag}", SeveridadAlerta.Critica, t0, activa: false, zona: zona),
            Alerta($"Vencida {tag}", SeveridadAlerta.Critica, t0, fechaFin: DateTime.UtcNow.AddMinutes(-1), zona: zona),
            Alerta($"Borrada {tag}", SeveridadAlerta.Critica, t0, deletedAt: DateTime.UtcNow, zona: zona),
            Alerta($"OtraZona {tag}", SeveridadAlerta.Critica, t0, zona: "Otra zona"));
        await Task.Delay(20);
        await SeedAsync(infoNueva);

        // The zone matches the alert's zonaAfectada like it matches names (case-insensitive contains); alerts of
        // other zones are left out. A zone with only matching alerts still answers 200.
        var root = await GetBundleAsync(tag);

        root.GetProperty("atractivos").GetArrayLength().Should().Be(0);
        root.GetProperty("servicios").GetArrayLength().Should().Be(0);
        var alertas = root.GetProperty("alertas").EnumerateArray()
            .Where(a => a.GetProperty("titulo").GetString()!.EndsWith(tag)).ToList();
        alertas.Select(a => a.GetProperty("titulo").GetString())
            .Should().Equal($"Critica {tag}", $"InfoNueva {tag}", $"InfoVieja {tag}");

        var first = alertas[0];
        PropertyNames(first).Should().Equal(AlertaProperties);
        first.GetProperty("id").GetGuid().Should().Be(critica.Id);
        first.GetProperty("descripcion").GetString().Should().Be("d");
        first.GetProperty("tipo").GetString().Should().Be("Lluvia");
        first.GetProperty("tipoValor").GetInt32().Should().Be(1);
        first.GetProperty("severidad").GetString().Should().Be("Critica");
        first.GetProperty("severidadValor").GetInt32().Should().Be(2);
        first.GetProperty("zonaAfectada").GetString().Should().Be(zona);
        first.GetProperty("fechaInicio").GetDateTime().ToUniversalTime().Should().Be(t0);
        first.GetProperty("fechaFin").ValueKind.Should().Be(JsonValueKind.Null);
        first.GetProperty("activa").GetBoolean().Should().BeTrue();
        first.GetProperty("creadaPor").GetString().Should().Be("admin@x");
        first.GetProperty("createdAt").GetDateTime().ToUniversalTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Bundle_GlobalAlertas_WithoutZona_AreInEveryZona_AndTodasHasEveryAlerta()
    {
        var tag = NewTag();
        await SeedAsync(
            Atractivo($"Mirador {tag}"),
            Alerta($"Global {tag}", SeveridadAlerta.Info, DateTime.UtcNow, zona: null),
            Alerta($"Vacia {tag}", SeveridadAlerta.Info, DateTime.UtcNow, zona: ""),
            Alerta($"Otra {tag}", SeveridadAlerta.Info, DateTime.UtcNow, zona: $"Otra zona {tag}x"));

        var zonaRoot = await GetBundleAsync($"Mirador {tag}");
        Titulos(zonaRoot, tag).Should().BeEquivalentTo($"Global {tag}", $"Vacia {tag}");

        var todas = await GetBundleAsync("todas");
        Titulos(todas, tag).Should().BeEquivalentTo($"Global {tag}", $"Vacia {tag}", $"Otra {tag}");
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static Atractivo Atractivo(string nombre, Guid? ubicacionId = null, Guid? categoriaId = null,
        bool esActivo = true, DateTime? deletedAt = null) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        UbicacionId = ubicacionId,
        CategoriaId = categoriaId,
        EsActivo = esActivo,
        DeletedAt = deletedAt,
    };

    private static Servicio Servicio(string nombre, Guid? ubicacionId = null, Guid? categoriaId = null, bool esActivo = true) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        UbicacionId = ubicacionId,
        CategoriaId = categoriaId,
        EsActivo = esActivo,
    };

    private static AlertaLocal Alerta(string titulo, SeveridadAlerta severidad, DateTime createdAt, bool activa = true,
        DateTime? fechaFin = null, DateTime? deletedAt = null, string? zona = "Otra zona") => new()
    {
        Id = Guid.NewGuid(),
        Titulo = titulo,
        Descripcion = "d",
        Tipo = TipoAlerta.Lluvia,
        Severidad = severidad,
        ZonaAfectada = zona,
        FechaInicio = createdAt,
        FechaFin = fechaFin,
        Activa = activa,
        CreadaPor = "admin@x",
        CreatedAt = createdAt,
        DeletedAt = deletedAt,
    };

    private static List<string> Titulos(JsonElement root, string tag) =>
        root.GetProperty("alertas").EnumerateArray().Select(e => e.GetProperty("titulo").GetString()!)
            .Where(t => t.EndsWith(tag)).ToList();

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static List<string> Names(JsonElement root, string list) =>
        root.GetProperty(list).EnumerateArray().Select(e => e.GetProperty("nombre").GetString()!).ToList();

    private async Task<JsonElement> GetBundleAsync(string zona)
    {
        var response = await _client.GetAsync($"/api/offline/bundle/{zona}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private async Task SeedAsync(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
