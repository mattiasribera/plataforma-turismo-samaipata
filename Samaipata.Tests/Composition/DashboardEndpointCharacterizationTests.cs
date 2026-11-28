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
/// Characterizes the dashboard statistics (GET /api/dashboard/stats, ViewerOrAbove) and the routes of
/// AdminController that share the same service (GET /api/admin/stats and /api/admin/estadisticas/heatmap,
/// SuperAdminOnly) over the real HTTP pipeline: policies, JSON property order, counters, placeholder values,
/// rankings, monthly telemetry and the heatmap GeoJSON. Each data test uses its own host so global counters
/// are isolated. Written against the pre-refactor DashboardService; the expected values must not change when
/// the vertical moves to Application handlers.
/// </summary>
public sealed class DashboardEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private static readonly string[] StatsProperties =
        ["totalAtractivos", "totalServicios", "totalDatosUtiles", "totalCategorias", "totalUbicaciones", "totalUsuarios",
         "atractivosActivos", "atractivosDestacados", "serviciosActivos", "serviciosDestacados", "visitasTotales",
         "interesDestacado", "topAtractivos", "visitasPorCategoria", "ultimasEdiciones", "categoriasPorTipo",
         "derivacionesMesActual", "derivacionesMesAnterior", "variacionPorcentual", "topAtractivosTelemetria",
         "topServiciosTelemetria", "totalWhatsApp", "totalLlamadas"];

    private static readonly string[] Counters =
        ["totalAtractivos", "totalServicios", "totalDatosUtiles", "totalCategorias", "totalUbicaciones", "totalUsuarios",
         "atractivosActivos", "atractivosDestacados", "serviciosActivos", "serviciosDestacados"];

    private readonly SamaipataApiFactory _factory;

    public DashboardEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
    }

    // ── authorization ────────────────────────────────────────

    [Theory]
    [InlineData("/api/dashboard/stats")]
    [InlineData("/api/admin/stats")]
    [InlineData("/api/admin/estadisticas/heatmap")]
    public async Task Anonymous_Returns401(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Moderador)]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.JefeTransito)]
    [InlineData(UserRole.SuperAdmin)]
    public async Task DashboardStats_ViewerOrAbove_Returns200(UserRole role)
    {
        var response = await SendAsync(_factory, "/api/dashboard/stats", role);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/api/admin/stats", UserRole.Viewer)]
    [InlineData("/api/admin/stats", UserRole.Editor)]
    [InlineData("/api/admin/stats", UserRole.JefeTransito)]
    [InlineData("/api/admin/estadisticas/heatmap", UserRole.Moderador)]
    [InlineData("/api/admin/estadisticas/heatmap", UserRole.Editor)]
    public async Task AdminRoutes_NotSuperAdmin_Returns403(string url, UserRole role)
    {
        var response = await SendAsync(_factory, url, role);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── GET /api/dashboard/stats and /api/admin/stats ───────

    [Fact]
    public async Task Stats_CategoriasPorTipo_OrderedByCountDescThenTipo()
    {
        using var factory = new SamaipataApiFactory();
        var tag = NewTag();
        // Seeded so insertion order differs from the expected order: (a 1), (c 2), (b 2).
        Categoria Cat(string tipo, int n) => new() { Id = Guid.NewGuid(), Nombre = $"{tipo} {n} {tag}", Slug = $"{tipo}-{n}-{tag}", Tipo = $"{tipo}-{tag}" };
        await SeedAsync(factory, Cat("a", 1), Cat("c", 1), Cat("c", 2), Cat("b", 1), Cat("b", 2));

        var stats = await GetJsonAsync(factory, "/api/dashboard/stats", UserRole.Viewer);

        var porTipo = stats.GetProperty("categoriasPorTipo").EnumerateArray()
            .Select(e => (Tipo: e.GetProperty("tipo").GetString()!, Count: e.GetProperty("count").GetInt32())).ToList();
        porTipo.Should().Equal(porTipo.OrderByDescending(t => t.Count).ThenBy(t => t.Tipo, StringComparer.Ordinal));
        porTipo.Where(t => t.Tipo.EndsWith(tag)).Select(t => t.Tipo)
            .Should().Equal($"b-{tag}", $"c-{tag}", $"a-{tag}");
    }

    [Fact]
    public async Task Stats_CountsRankingsTelemetry_AndAdminStatsIsIdentical()
    {
        using var factory = new SamaipataApiFactory();
        var before = await GetJsonAsync(factory, "/api/dashboard/stats", UserRole.Viewer);
        PropertyNames(before).Should().Equal(StatsProperties);

        var tag = NewTag();
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"c-{tag}", Tipo = "Atractivo" };
        var inactiva = new Categoria { Id = Guid.NewGuid(), Nombre = $"Off {tag}", Slug = $"o-{tag}", Tipo = "Servicio", EsActiva = false };
        var top1 = Atractivo($"zzzz2 {tag}", categoria.Id, esDestacado: true);
        var top2 = Atractivo($"zzzz1 {tag}", null, esActivo: false);
        var servicio = Servicio($"Serv {tag}", esDestacado: true);
        var servicioOff = Servicio($"ServOff {tag}", esActivo: false);
        await SeedAsync(factory, categoria, inactiva, top1, top2, servicio, servicioOff,
            new Ubicacion { Id = Guid.NewGuid(), Nombre = $"U {tag}", Slug = $"u-{tag}" },
            new DatoUtil { Id = Guid.NewGuid(), Titulo = $"D {tag}", Categoria = "Hospital" },
            new Usuario { Id = Guid.NewGuid(), Email = $"{tag}@x", Nombre = "U", PasswordHash = "x", Rol = UserRole.Viewer });

        // Telemetry: 3 this month (2 for top1, 1 for servicio), 2 last month; CreatedAt is stamped on insert,
        // so last month's rows are moved back with an update.
        var now = DateTime.UtcNow;
        var lastMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(-3);
        var current = new[]
        {
            Metrica(top1.Id, "Atractivo", "WhatsAppClick"),
            Metrica(top1.Id, "Atractivo", "LlamadaClick"),
            Metrica(servicio.Id, "Servicio", "WhatsAppClick"),
        };
        var previous = new[] { Metrica(top1.Id, "Atractivo", "Vista"), Metrica(servicio.Id, "Servicio", "Vista") };
        await SeedAsync(factory, current.Concat(previous).Cast<object>().ToArray());
        await UpdateAsync(factory, previous, m => m.CreatedAt = lastMonth);

        var after = await GetJsonAsync(factory, "/api/dashboard/stats", UserRole.Viewer);

        var deltas = Counters.ToDictionary(c => c, c => after.GetProperty(c).GetInt32() - before.GetProperty(c).GetInt32());
        deltas.Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["totalAtractivos"] = 2, ["totalServicios"] = 2, ["totalDatosUtiles"] = 1, ["totalCategorias"] = 1,
            ["totalUbicaciones"] = 1, ["totalUsuarios"] = 1, ["atractivosActivos"] = 1, ["atractivosDestacados"] = 1,
            ["serviciosActivos"] = 1, ["serviciosDestacados"] = 1,
        });
        // No data source records page visits: there is no visit table or counter column, and MetricasVisita only
        // receives the WhatsApp/call clicks posted to /api/v1/telemetria/interaccion. visitasTotales, visitasCount
        // and visitasPorCategoria stay 0 until visit tracking exists; the seeded "Vista" metrics only count as
        // derivations.
        after.GetProperty("visitasTotales").GetInt32().Should().Be(0);

        // Top atractivos: name descending (inactive included), category name or "General", visits always 0.
        var top = after.GetProperty("topAtractivos").EnumerateArray().ToList();
        top.Should().HaveCount(c => c <= 5);
        PropertyNames(top[0]).Should().Equal("id", "nombre", "categoria", "visitasCount");
        top[0].GetProperty("nombre").GetString().Should().Be($"zzzz2 {tag}");
        top[0].GetProperty("categoria").GetProperty("nombre").GetString().Should().Be($"Cat {tag}");
        top[0].GetProperty("visitasCount").GetInt32().Should().Be(0);
        top[1].GetProperty("nombre").GetString().Should().Be($"zzzz1 {tag}");
        top[1].GetProperty("categoria").GetProperty("nombre").GetString().Should().Be("General");
        after.GetProperty("interesDestacado").GetString().Should().Be($"zzzz2 {tag}");

        var porCategoria = after.GetProperty("visitasPorCategoria").EnumerateArray().ToList();
        porCategoria.Should().HaveCount(c => c <= 6);
        porCategoria.Should().OnlyContain(v => v.GetProperty("visitas").GetInt32() == 0);
        PropertyNames(porCategoria[0]).Should().Equal("nombre", "visitas");

        var ediciones = after.GetProperty("ultimasEdiciones").EnumerateArray().ToList();
        ediciones.Should().HaveCount(c => c <= 10);
        PropertyNames(ediciones[0]).Should().Equal("id", "nombre", "tipo", "updatedAt");

        var porTipo = after.GetProperty("categoriasPorTipo").EnumerateArray()
            .ToDictionary(t => t.GetProperty("tipo").GetString()!, t => t.GetProperty("count").GetInt32());
        var porTipoBefore = before.GetProperty("categoriasPorTipo").EnumerateArray()
            .ToDictionary(t => t.GetProperty("tipo").GetString()!, t => t.GetProperty("count").GetInt32());
        // Grouped over active, not deleted categories only: the inactive "Servicio" category is not counted.
        (porTipo["Atractivo"] - porTipoBefore.GetValueOrDefault("Atractivo")).Should().Be(1);
        (porTipo.GetValueOrDefault("Servicio") - porTipoBefore.GetValueOrDefault("Servicio")).Should().Be(0);

        after.GetProperty("derivacionesMesActual").GetInt32().Should().Be(3);
        after.GetProperty("derivacionesMesAnterior").GetInt32().Should().Be(2);
        after.GetProperty("variacionPorcentual").GetDouble().Should().Be(50.0);
        after.GetProperty("totalWhatsApp").GetInt32().Should().Be(2);
        after.GetProperty("totalLlamadas").GetInt32().Should().Be(1);

        var topAtrTel = after.GetProperty("topAtractivosTelemetria").EnumerateArray().ToList();
        topAtrTel.Should().ContainSingle();
        PropertyNames(topAtrTel[0]).Should().Equal("id", "nombre", "totalInteracciones");
        topAtrTel[0].GetProperty("id").GetGuid().Should().Be(top1.Id);
        topAtrTel[0].GetProperty("nombre").GetString().Should().Be($"zzzz2 {tag}");
        topAtrTel[0].GetProperty("totalInteracciones").GetInt32().Should().Be(3);
        var topSerTel = after.GetProperty("topServiciosTelemetria").EnumerateArray().ToList();
        topSerTel.Should().ContainSingle();
        topSerTel[0].GetProperty("nombre").GetString().Should().Be($"Serv {tag}");
        topSerTel[0].GetProperty("totalInteracciones").GetInt32().Should().Be(2);

        var dashboardBody = await GetBodyAsync(factory, "/api/dashboard/stats", UserRole.Viewer);
        var adminBody = await GetBodyAsync(factory, "/api/admin/stats", UserRole.SuperAdmin);
        adminBody.Should().Be(dashboardBody);
    }

    [Fact]
    public async Task Stats_NoPreviousMonth_VariationIsZero()
    {
        using var factory = new SamaipataApiFactory();
        await SeedAsync(factory, Metrica(Guid.NewGuid(), "Atractivo", "Vista"));

        var stats = await GetJsonAsync(factory, "/api/dashboard/stats", UserRole.Viewer);

        stats.GetProperty("derivacionesMesActual").GetInt32().Should().Be(1);
        stats.GetProperty("derivacionesMesAnterior").GetInt32().Should().Be(0);
        stats.GetProperty("variacionPorcentual").GetDouble().Should().Be(0);
        // A metric whose entity does not exist is dropped by the ranking join.
        stats.GetProperty("topAtractivosTelemetria").GetArrayLength().Should().Be(0);
    }

    // ── GET /api/admin/estadisticas/heatmap ─────────────────

    [Fact]
    public async Task Heatmap_Empty_ReturnsEmptyFeatureCollection()
    {
        using var factory = new SamaipataApiFactory();

        var body = await GetBodyAsync(factory, "/api/admin/estadisticas/heatmap", UserRole.SuperAdmin);

        body.Should().Be("{\"type\":\"FeatureCollection\",\"features\":[]}");
    }

    [Fact]
    public async Task Heatmap_MergesAtractivosAndServiciosByCoordinates_WithNormalizedWeight()
    {
        using var factory = new SamaipataApiFactory();
        var a1 = Atractivo("H1", null);
        a1.Latitud = -18.5;
        a1.Longitud = -63.5;
        var a2 = Atractivo("H2", null);
        a2.Latitud = -18.25;
        a2.Longitud = -63.75;
        var sinCoords = Atractivo("H3", null);
        var s1 = Servicio("HS");
        s1.Latitud = -18.5;
        s1.Longitud = -63.5;
        await SeedAsync(factory, a1, a2, sinCoords, s1);
        await SeedAsync(factory,
            Metrica(a1.Id, "Atractivo", "Vista"), Metrica(a1.Id, "Atractivo", "Vista"),
            Metrica(s1.Id, "Servicio", "Vista"), Metrica(a2.Id, "Atractivo", "Vista"),
            Metrica(sinCoords.Id, "Atractivo", "Vista"), Metrica(a1.Id, "Servicio", "Vista"));

        var root = await GetJsonAsync(factory, "/api/admin/estadisticas/heatmap", UserRole.SuperAdmin);

        PropertyNames(root).Should().Equal("type", "features");
        root.GetProperty("type").GetString().Should().Be("FeatureCollection");
        var features = root.GetProperty("features").EnumerateArray().ToList();
        features.Select(f => f.GetRawText()).Should().BeEquivalentTo(
            "{\"type\":\"Feature\",\"geometry\":{\"type\":\"Point\",\"coordinates\":[-63.5,-18.5]},\"properties\":{\"weight\":3,\"weight_norm\":1}}",
            "{\"type\":\"Feature\",\"geometry\":{\"type\":\"Point\",\"coordinates\":[-63.75,-18.25]},\"properties\":{\"weight\":1,\"weight_norm\":0.33}}");
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static Atractivo Atractivo(string nombre, Guid? categoriaId, bool esActivo = true, bool esDestacado = false) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        CategoriaId = categoriaId,
        EsActivo = esActivo,
        EsDestacado = esDestacado,
    };

    private static Servicio Servicio(string nombre, bool esActivo = true, bool esDestacado = false) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        EsActivo = esActivo,
        EsDestacado = esDestacado,
    };

    private static MetricaVisita Metrica(Guid entidadId, string tipo, string accion) => new()
    {
        Id = Guid.NewGuid(),
        EntidadId = entidadId,
        Tipo = tipo,
        Accion = accion,
    };

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private static async Task SeedAsync(SamaipataApiFactory factory, params object[] entities)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    private static async Task UpdateAsync<T>(SamaipataApiFactory factory, IEnumerable<T> entities, Action<T> change) where T : class
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        foreach (var entity in entities)
        {
            db.Attach(entity);
            change(entity);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<JsonElement> GetJsonAsync(SamaipataApiFactory factory, string url, UserRole role)
    {
        var response = await SendAsync(factory, url, role);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static async Task<string> GetBodyAsync(SamaipataApiFactory factory, string url, UserRole role)
    {
        var response = await SendAsync(factory, url, role);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        return await response.Content.ReadAsStringAsync();
    }

    private static async Task<HttpResponseMessage> SendAsync(SamaipataApiFactory factory, string url, UserRole role)
    {
        string token;
        using (var scope = factory.Services.CreateScope())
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
        return await factory.CreateClient().SendAsync(request);
    }
}
