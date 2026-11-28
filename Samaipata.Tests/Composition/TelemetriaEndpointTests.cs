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
/// POST /api/v1/telemetria/interaccion over the real HTTP pipeline: the public web reports WhatsApp and call
/// clicks on servicios and atractivos, and each accepted click becomes one <see cref="MetricaVisita"/> row that
/// the dashboard counts.
/// </summary>
public sealed class TelemetriaEndpointTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/v1/telemetria/interaccion";

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public TelemetriaEndpointTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("Servicio", "WhatsAppClick")]
    [InlineData("Servicio", "LlamadaClick")]
    [InlineData("Atractivo", "WhatsAppClick")]
    [InlineData("Atractivo", "LlamadaClick")]
    public async Task Post_Anonymous_KnownEntity_Returns204_AndStoresOneMetric(string tipo, string accion)
    {
        var id = await SeedEntityAsync(_factory, tipo);

        var response = await PostAsync(_client, Body(id, tipo, accion));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var metric = (await MetricsForAsync(id)).Should().ContainSingle().Subject;
        metric.Tipo.Should().Be(tipo);
        metric.Accion.Should().Be(accion);
        metric.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData("Servicio")]
    [InlineData("Atractivo")]
    public async Task Post_InactiveEntity_IsStillRecorded(string tipo)
    {
        var id = await SeedEntityAsync(_factory, tipo, esActivo: false);

        var response = await PostAsync(_client, Body(id, tipo, "WhatsAppClick"));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await MetricsForAsync(id)).Should().ContainSingle();
    }

    [Theory]
    [InlineData("""{"entidadId":"{id}","tipoEntidad":"Ubicacion","accion":"WhatsAppClick"}""", "TipoEntidad")]
    [InlineData("""{"entidadId":"{id}","tipoEntidad":"servicio","accion":"WhatsAppClick"}""", "TipoEntidad")]
    [InlineData("""{"entidadId":"{id}","accion":"WhatsAppClick"}""", "TipoEntidad")]
    [InlineData("""{"entidadId":"{id}","tipoEntidad":"Servicio","accion":"Vista"}""", "Accion")]
    [InlineData("""{"entidadId":"{id}","tipoEntidad":"Servicio","accion":""}""", "Accion")]
    [InlineData("""{"entidadId":"{id}","tipoEntidad":"Servicio"}""", "Accion")]
    [InlineData("""{"entidadId":"00000000-0000-0000-0000-000000000000","tipoEntidad":"Servicio","accion":"WhatsAppClick"}""", "EntidadId")]
    [InlineData("""{"tipoEntidad":"Servicio","accion":"WhatsAppClick"}""", "EntidadId")]
    public async Task Post_InvalidBody_Returns400ValidationProblem_AndStoresNothing(string template, string invalidField)
    {
        var id = await SeedEntityAsync(_factory, "Servicio");

        var response = await PostAsync(_client, template.Replace("{id}", id.ToString()));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        errors.EnumerateObject().Select(p => p.Name).Should().Contain(invalidField);
        (await MetricsForAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Post_MalformedEntityId_Returns400()
    {
        var response = await PostAsync(_client, """{"entidadId":"not-a-guid","tipoEntidad":"Servicio","accion":"WhatsAppClick"}""");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Theory]
    [InlineData("Servicio")]
    [InlineData("Atractivo")]
    public async Task Post_UnknownEntity_Returns404_AndStoresNothing(string tipo)
    {
        var id = Guid.NewGuid();

        var response = await PostAsync(_client, Body(id, tipo, "LlamadaClick"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await MetricsForAsync(id)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Servicio", "Atractivo")]
    [InlineData("Atractivo", "Servicio")]
    public async Task Post_IdOfTheOtherTipo_Returns404(string seededTipo, string postedTipo)
    {
        var id = await SeedEntityAsync(_factory, seededTipo);

        var response = await PostAsync(_client, Body(id, postedTipo, "WhatsAppClick"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await MetricsForAsync(id)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Servicio", true, false)]
    [InlineData("Servicio", false, true)]
    [InlineData("Atractivo", true, false)]
    [InlineData("Atractivo", false, true)]
    public async Task Post_SoftDeletedEntity_Returns404(string tipo, bool isDeleted, bool deletedAt)
    {
        var id = await SeedEntityAsync(_factory, tipo, isDeleted: isDeleted, deletedAt: deletedAt ? DateTime.UtcNow : null);

        var response = await PostAsync(_client, Body(id, tipo, "WhatsAppClick"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await MetricsForAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Post_RecordedClicks_AreCountedByTheDashboard()
    {
        using var factory = new SamaipataApiFactory();
        var client = factory.CreateClient();
        var servicio = await SeedEntityAsync(factory, "Servicio");
        var atractivo = await SeedEntityAsync(factory, "Atractivo");
        var before = await DashboardStatsAsync(factory);

        (await PostAsync(client, Body(servicio, "Servicio", "WhatsAppClick"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(client, Body(atractivo, "Atractivo", "WhatsAppClick"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(client, Body(atractivo, "Atractivo", "LlamadaClick"))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var after = await DashboardStatsAsync(factory);
        (after.GetProperty("totalWhatsApp").GetInt32() - before.GetProperty("totalWhatsApp").GetInt32()).Should().Be(2);
        (after.GetProperty("totalLlamadas").GetInt32() - before.GetProperty("totalLlamadas").GetInt32()).Should().Be(1);
    }

    [Fact]
    public async Task Preflight_FromAllowedOrigin_AllowsJsonPost()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, Route);
        request.Headers.Add("Origin", SamaipataApiFactory.AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        var response = await _client.SendAsync(request);

        response.IsSuccessStatusCode.Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle(SamaipataApiFactory.AllowedOrigin);
        response.Headers.GetValues("Access-Control-Allow-Methods").Single().Should().Contain("POST");
        response.Headers.GetValues("Access-Control-Allow-Headers").Single().Should().ContainEquivalentOf("content-type");
    }

    [Fact]
    public async Task Preflight_FromOtherOrigin_IsNotAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, Route);
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    // ── helpers ──────────────────────────────────────────────

    private static string Body(Guid id, string tipo, string accion) =>
        JsonSerializer.Serialize(new { entidadId = id, tipoEntidad = tipo, accion });

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string json) =>
        client.PostAsync(Route, new StringContent(json, Encoding.UTF8, "application/json"));

    private static async Task<Guid> SeedEntityAsync(
        SamaipataApiFactory factory, string tipo, bool esActivo = true, bool isDeleted = false, DateTime? deletedAt = null)
    {
        var id = Guid.NewGuid();
        var slug = $"slug-{Guid.NewGuid():N}";
        object entity = tipo == "Servicio"
            ? new Servicio { Id = id, Nombre = $"Serv {id:N}", Slug = slug, EsActivo = esActivo, IsDeleted = isDeleted, DeletedAt = deletedAt }
            : new Atractivo { Id = id, Nombre = $"Atr {id:N}", Slug = slug, EsActivo = esActivo, IsDeleted = isDeleted, DeletedAt = deletedAt };

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<List<MetricaVisita>> MetricsForAsync(Guid entidadId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.MetricasVisita.AsNoTracking().Where(m => m.EntidadId == entidadId).ToListAsync();
    }

    private static async Task<JsonElement> DashboardStatsAsync(SamaipataApiFactory factory)
    {
        string token;
        using (var scope = factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(),
                Email = "viewer@samaipata.test",
                Nombre = "Test Viewer",
                Rol = UserRole.Viewer,
                EsActivo = true,
            });
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/stats");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await factory.CreateClient().SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
}
