using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Samaipata.API.Controllers;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes the published road status over the real HTTP pipeline: the deprecated legacy routes
/// (<c>api/carretera</c>, <c>api/carretera/tramos</c>) and the canonical <c>api/v1/carretera</c> routes. Covers
/// status codes, RoadAdmin authorization, JSON property names and order, Deprecation/Link headers and the warning
/// log on legacy routes, the explicit FluentValidation call on PUT estado, the distributed (legacy GET, 30 s) and
/// process-local (summary, 5 min) caches and their invalidation on writes, override bookkeeping, push alerts,
/// the ABC proxy routes and the ABC sync status. Every data test boots its own host. Written against the
/// pre-refactor CarreteraService; the expected values must not change when the vertical moves to Application
/// handlers.
/// </summary>
public sealed class CarreteraEndpointCharacterizationTests
{
    private const string StoredTramos =
        "{\"sc-la-guardia\":{\"NivelAlerta\":3,\"Mensaje\":\"Derrumbe\"},\"zona-desconocida\":{\"NivelAlerta\":2,\"Mensaje\":\"x\"}}";

    private static readonly DateTime Fecha = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static readonly string[] ZonaOrder =
        ["sc-la-guardia", "la-guardia-el-torno", "el-torno-angostura", "angostura-bermejo", "bermejo-cuevas", "cuevas-samaipata"];

    private static readonly string[] EstadoProperties =
        ["id", "nivelAlerta", "mensajeDetalle", "fechaActualizacion", "actualizadoPor", "tramosJson"];

    private static readonly string[] ResponseProperties =
        ["nivelAlertaGeneral", "mensajeGeneral", "fechaActualizacion", "actualizadoPor", "tramos"];

    private static readonly string[] SummaryProperties =
        ["status", "reason", "isManual", "nivelAlerta", "lastUpdate", "actualizadoPor"];

    private static readonly string[] SyncStatusProperties =
        ["available", "lastAttemptUtc", "lastSuccessUtc", "lastError", "consecutiveFailures", "nextAttemptUtc"];

    // ── reads ────────────────────────────────────────────────

    [Fact]
    public async Task LegacyGet_ReturnsStoredStatus_WithDeprecationHeaders_AndOneWarningLog()
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.Client.GetAsync("/api/carretera");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        AssertDeprecated(response, "/api/v1/carretera/estado");
        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal(EstadoProperties);
        json.GetProperty("id").GetInt32().Should().Be(1);
        json.GetProperty("nivelAlerta").GetString().Should().Be("Cerrado");
        json.GetProperty("mensajeDetalle").GetString().Should().Be("Cerrado por derrumbe");
        json.GetProperty("fechaActualizacion").GetString().Should().Be("2026-01-02T03:04:05Z");
        json.GetProperty("actualizadoPor").GetString().Should().Be("abc-sync");
        json.GetProperty("tramosJson").GetString().Should().Be(StoredTramos);

        host.Logs.Warnings("Samaipata.API.Controllers.CarreteraController").Should().Equal(
            "Deprecated route GET /api/carretera called; use /api/v1/carretera/estado instead");
    }

    [Theory]
    [InlineData("/api/carretera/tramos", true)]
    [InlineData("/api/v1/carretera/estado", false)]
    [InlineData("/api/v1/carretera/tramos", false)]
    public async Task GetWithTramos_ReturnsAllZonesInFixedOrder(string url, bool legacy)
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.Client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        if (legacy)
        {
            AssertDeprecated(response, "/api/v1/carretera/tramos");
            host.Logs.Warnings("Samaipata.API.Controllers.CarreteraController").Should().Equal(
                "Deprecated route GET /api/carretera/tramos called; use /api/v1/carretera/tramos instead");
        }
        else
        {
            response.Headers.Contains("Deprecation").Should().BeFalse();
            response.Headers.Contains("Link").Should().BeFalse();
        }

        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal(ResponseProperties);
        json.GetProperty("nivelAlertaGeneral").GetInt32().Should().Be(3);
        json.GetProperty("mensajeGeneral").GetString().Should().Be("Cerrado por derrumbe");
        json.GetProperty("fechaActualizacion").GetString().Should().Be("2026-01-02T03:04:05Z");
        json.GetProperty("actualizadoPor").GetString().Should().Be("abc-sync");

        var tramos = json.GetProperty("tramos").EnumerateArray().ToList();
        tramos.Select(t => t.GetProperty("zona").GetString()).Should().Equal(ZonaOrder);
        PropertyNames(tramos[0]).Should().Equal("zona", "nivelAlerta", "mensaje");
        tramos[0].GetProperty("nivelAlerta").GetInt32().Should().Be(3);
        tramos[0].GetProperty("mensaje").GetString().Should().Be("Derrumbe");
        tramos.Skip(1).Should().OnlyContain(t =>
            t.GetProperty("nivelAlerta").GetInt32() == 1 && t.GetProperty("mensaje").ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task Get_MalformedTramosJson_ReportsEveryZoneAsLibre()
    {
        var estado = Seeded();
        estado.TramosJson = "not json";
        using var host = await RoadHost.StartAsync(estado);

        var json = await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/tramos"));

        json.GetProperty("nivelAlertaGeneral").GetInt32().Should().Be(3);
        json.GetProperty("tramos").EnumerateArray().Should().HaveCount(6)
            .And.OnlyContain(t => t.GetProperty("nivelAlerta").GetInt32() == 1);
    }

    [Theory]
    [InlineData("/api/carretera")]
    [InlineData("/api/v1/carretera/estado")]
    [InlineData("/api/v1/carretera/summary")]
    public async Task Get_EmptyDatabase_CreatesTheDefaultRow(string url)
    {
        using var host = await RoadHost.StartAsync(null);

        var response = await host.Client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stored = await host.StoredAsync();
        stored.Id.Should().Be(1);
        stored.NivelAlerta.Should().Be(NivelAlerta.Libre);
        stored.MensajeDetalle.Should().BeNull();
        stored.TramosJson.Should().BeNull();
        stored.TieneOverrideManual.Should().BeFalse();
    }

    [Fact]
    public async Task LegacyGet_EmptyDatabase_ReturnsDefaultRow()
    {
        using var host = await RoadHost.StartAsync(null);

        var json = await JsonAsync(await host.Client.GetAsync("/api/carretera"));

        json.GetProperty("id").GetInt32().Should().Be(1);
        json.GetProperty("nivelAlerta").GetString().Should().Be("Libre");
        json.GetProperty("mensajeDetalle").ValueKind.Should().Be(JsonValueKind.Null);
        json.GetProperty("tramosJson").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData(NivelAlerta.Cerrado, "abc-sync", "Cerrado", false)]
    [InlineData(NivelAlerta.Precaucion, "Manual", "Precaución", true)]
    [InlineData(NivelAlerta.Libre, null, "Libre", false)]
    [InlineData((NivelAlerta)0, null, "Libre", false)]
    public async Task Summary_MapsTheStoredStatus(NivelAlerta nivel, string? actualizadoPor, string status, bool isManual)
    {
        var estado = Seeded();
        estado.NivelAlerta = nivel;
        estado.ActualizadoPor = actualizadoPor;
        using var host = await RoadHost.StartAsync(estado);

        var response = await host.Client.GetAsync("/api/v1/carretera/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("Deprecation").Should().BeFalse();
        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal(SummaryProperties);
        json.GetProperty("status").GetString().Should().Be(status);
        json.GetProperty("reason").GetString().Should().Be("Cerrado por derrumbe");
        json.GetProperty("isManual").GetBoolean().Should().Be(isManual);
        json.GetProperty("nivelAlerta").GetInt32().Should().Be((int)nivel);
        json.GetProperty("lastUpdate").GetString().Should().Be("2026-01-02T03:04:05Z");
        if (actualizadoPor is null)
            json.GetProperty("actualizadoPor").ValueKind.Should().Be(JsonValueKind.Null);
        else
            json.GetProperty("actualizadoPor").GetString().Should().Be(actualizadoPor);
    }

    // ── caches and invalidation ──────────────────────────────

    [Fact]
    public async Task Summary_IsCachedUntilAWriteInvalidatesIt()
    {
        using var host = await RoadHost.StartAsync(Seeded());
        (await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/summary")))
            .GetProperty("status").GetString().Should().Be("Cerrado");

        await host.UpdateStoredAsync(e => { e.NivelAlerta = NivelAlerta.Libre; e.MensajeDetalle = "Abierta"; });
        var cached = await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/summary"));
        cached.GetProperty("status").GetString().Should().Be("Cerrado");
        cached.GetProperty("reason").GetString().Should().Be("Cerrado por derrumbe");

        (await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/estado", UserRole.JefeTransito,
            new { nivelAlerta = 2, mensajeDetalle = "Neblina" })).StatusCode.Should().Be(HttpStatusCode.OK);

        var fresh = await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/summary"));
        fresh.GetProperty("status").GetString().Should().Be("Precaución");
        fresh.GetProperty("reason").GetString().Should().Be("Neblina");
        fresh.GetProperty("isManual").GetBoolean().Should().BeFalse();
        fresh.GetProperty("actualizadoPor").GetString().Should().Be("JefeTransito@samaipata.test");
    }

    [Fact]
    public async Task LegacyGet_IsCachedUntilAWriteInvalidatesIt_WhileV1ReadsAreNotCached()
    {
        using var host = await RoadHost.StartAsync(Seeded());
        (await JsonAsync(await host.Client.GetAsync("/api/carretera")))
            .GetProperty("nivelAlerta").GetString().Should().Be("Cerrado");

        await host.UpdateStoredAsync(e => e.NivelAlerta = NivelAlerta.Precaucion);
        (await JsonAsync(await host.Client.GetAsync("/api/carretera")))
            .GetProperty("nivelAlerta").GetString().Should().Be("Cerrado");
        (await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/estado")))
            .GetProperty("nivelAlertaGeneral").GetInt32().Should().Be(2);

        (await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/tramos", UserRole.SuperAdmin,
            new { tramos = new[] { new { zona = "bermejo-cuevas", nivelAlerta = 1, mensaje = (string?)null } } }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await JsonAsync(await host.Client.GetAsync("/api/carretera")))
            .GetProperty("nivelAlerta").GetString().Should().Be("Cerrado");
    }

    // ── authorization ────────────────────────────────────────

    [Theory]
    [InlineData("/api/carretera")]
    [InlineData("/api/carretera/tramos")]
    [InlineData("/api/v1/carretera/estado")]
    [InlineData("/api/v1/carretera/tramos")]
    public async Task Writes_Anonymous_Returns401_WithoutDeprecationHeader(string url)
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.Client.PutAsJsonAsync(url, new { nivelAlerta = 2 });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Contains("Deprecation").Should().BeFalse();
        (await host.StoredAsync()).NivelAlerta.Should().Be(NivelAlerta.Cerrado);
    }

    [Theory]
    [InlineData("/api/carretera", UserRole.Editor)]
    [InlineData("/api/carretera/tramos", UserRole.Viewer)]
    [InlineData("/api/v1/carretera/estado", UserRole.Moderador)]
    [InlineData("/api/v1/carretera/tramos", UserRole.Editor)]
    [InlineData("/api/v1/carretera/abc/sync-status", UserRole.Editor)]
    public async Task RoadAdminRoutes_OtherRoles_Return403(string url, UserRole role)
    {
        using var host = await RoadHost.StartAsync(Seeded());
        var method = url.EndsWith("sync-status") ? HttpMethod.Get : HttpMethod.Put;

        var response = await host.SendAsync(method, url, role,
            new { nivelAlerta = 2, tramos = new[] { new { zona = "bermejo-cuevas", nivelAlerta = 2 } } });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.StoredAsync()).NivelAlerta.Should().Be(NivelAlerta.Cerrado);
    }

    [Fact]
    public async Task SyncStatus_Anonymous_Returns401()
    {
        using var host = await RoadHost.StartAsync(Seeded());

        (await host.Client.GetAsync("/api/v1/carretera/abc/sync-status")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public void Attributes_PolicyRateLimitAndDeprecation()
    {
        typeof(CarreteraV1Controller).GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName.Should().Be("PublicEndpoints");
        typeof(CarreteraController).GetCustomAttribute<EnableRateLimitingAttribute>().Should().BeNull();

        foreach (var name in new[] { "UpdateEstado", "UpdateTramos" })
        {
            typeof(CarreteraController).GetMethod(name)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be("RoadAdmin");
            typeof(CarreteraV1Controller).GetMethod(name)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy.Should().Be("RoadAdmin");
        }

        typeof(CarreteraV1Controller).GetMethod("GetAbcSyncStatus")!.GetCustomAttribute<AuthorizeAttribute>()!.Policy
            .Should().Be("RoadAdmin");
        typeof(CarreteraController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
            .Should().HaveCount(4).And.OnlyContain(m => m.GetCustomAttribute<ObsoleteAttribute>() != null);
    }

    // ── PUT estado ───────────────────────────────────────────

    [Theory]
    [InlineData("/api/carretera", "{}")]
    [InlineData("/api/carretera", "{\"nivelAlerta\":0}")]
    [InlineData("/api/carretera", "{\"nivelAlerta\":4}")]
    [InlineData("/api/carretera", "{\"nivelAlerta\":-1}")]
    [InlineData("/api/v1/carretera/estado", "{}")]
    [InlineData("/api/v1/carretera/estado", "{\"nivelAlerta\":0}")]
    [InlineData("/api/v1/carretera/estado", "{\"nivelAlerta\":4}")]
    [InlineData("/api/v1/carretera/estado", "{\"nivelAlerta\":-1}")]
    public async Task PutEstado_InvalidNivel_Returns400ValidationProblem_AndLeavesStateUnchanged(string url, string body)
    {
        using var host = await RoadHost.StartAsync(Seeded());
        (await host.Client.GetAsync("/api/v1/carretera/summary")).EnsureSuccessStatusCode();

        var response = await host.SendRawAsync(HttpMethod.Put, url, UserRole.JefeTransito, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal("title", "status", "errors");
        json.GetProperty("title").GetString().Should().Be("One or more validation errors occurred.");
        json.GetProperty("status").GetInt32().Should().Be(400);
        PropertyNames(json.GetProperty("errors")).Should().Equal("NivelAlerta");
        json.GetProperty("errors").GetProperty("NivelAlerta").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("El nivel de alerta debe ser 1 (Libre), 2 (Precaución) o 3 (Cerrado)");
        if (url == "/api/carretera")
            AssertDeprecated(response, "/api/v1/carretera/estado");

        await AssertSeededUnchangedAsync(host);
        (await JsonAsync(await host.Client.GetAsync("/api/v1/carretera/summary")))
            .GetProperty("status").GetString().Should().Be("Cerrado");
        await host.Push.AssertNoCallsAsync();
    }

    [Fact]
    public async Task PutEstado_LongTexts_Returns400WithEveryFailingProperty()
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/estado", UserRole.SuperAdmin,
            new { nivelAlerta = 2, mensajeDetalle = new string('m', 501), overrideReason = new string('r', 301) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await JsonAsync(response)).GetProperty("errors");
        PropertyNames(errors).Should().Equal("MensajeDetalle", "OverrideReason");
        errors.GetProperty("MensajeDetalle")[0].GetString().Should().Be("El mensaje detalle no puede superar los 500 caracteres");
        errors.GetProperty("OverrideReason")[0].GetString().Should().Be("La razón del override no puede superar los 300 caracteres");
        await AssertSeededUnchangedAsync(host);
    }

    [Theory]
    [InlineData("/api/carretera")]
    [InlineData("/api/v1/carretera/estado")]
    public async Task PutEstado_Valid_StoresManualOverride_KeepsOmittedTramos_AndSendsPush(string url)
    {
        using var host = await RoadHost.StartAsync(Seeded());
        var before = DateTime.UtcNow;

        var response = await host.SendAsync(HttpMethod.Put, url, UserRole.JefeTransito,
            new { nivelAlerta = 2, mensajeDetalle = "Neblina densa", overrideReason = "Reporte policial" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        if (url == "/api/carretera")
        {
            AssertDeprecated(response, "/api/v1/carretera/estado");
            host.Logs.Warnings("Samaipata.API.Controllers.CarreteraController").Should().Equal(
                "Deprecated route PUT /api/carretera called; use /api/v1/carretera/estado instead");
        }
        else
        {
            response.Headers.Contains("Deprecation").Should().BeFalse();
        }

        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal(EstadoProperties);
        json.GetProperty("id").GetInt32().Should().Be(1);
        json.GetProperty("nivelAlerta").GetString().Should().Be("Precaucion");
        json.GetProperty("mensajeDetalle").GetString().Should().Be("Neblina densa");
        json.GetProperty("fechaActualizacion").GetDateTime().Should().BeOnOrAfter(before);
        json.GetProperty("actualizadoPor").GetString().Should().Be("JefeTransito@samaipata.test");
        json.GetProperty("tramosJson").GetString().Should().Be(StoredTramos);

        var stored = await host.StoredAsync();
        stored.NivelAlerta.Should().Be(NivelAlerta.Precaucion);
        stored.MensajeDetalle.Should().Be("Neblina densa");
        stored.TramosJson.Should().Be(StoredTramos);
        stored.ActualizadoPor.Should().Be("JefeTransito@samaipata.test");
        stored.FechaActualizacion.Should().BeOnOrAfter(before);
        stored.TieneOverrideManual.Should().BeTrue();
        stored.OverridePor.Should().Be("JefeTransito@samaipata.test");
        stored.OverrideFecha.Should().BeOnOrAfter(before);
        stored.OverrideNivel.Should().Be(NivelAlerta.Precaucion);
        stored.OverrideZona.Should().BeNull();
        stored.OverrideReason.Should().Be("Reporte policial");
        stored.OverrideExpira.Should().BeCloseTo(DateTime.UtcNow.AddHours(6), TimeSpan.FromMinutes(1));

        (await host.Push.WaitForCallAsync()).Should().Be(
            new PushCall(NivelAlerta.Precaucion, "🟡 Precaución en la Carretera", "Neblina densa", null));
    }

    [Fact]
    public async Task PutEstado_ExplicitTramosAndExpiry_AreStored_AndCerradoPushTitle()
    {
        using var host = await RoadHost.StartAsync(Seeded());
        const string tramos = "{\"bermejo-cuevas\":{\"NivelAlerta\":3,\"Mensaje\":null}}";
        var expira = new DateTime(2030, 5, 6, 7, 8, 9, DateTimeKind.Utc);

        var response = await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/estado", UserRole.SuperAdmin,
            new { nivelAlerta = 3, tramosJson = tramos, overrideExpiresAt = expira });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await JsonAsync(response);
        json.GetProperty("mensajeDetalle").ValueKind.Should().Be(JsonValueKind.Null);
        json.GetProperty("tramosJson").GetString().Should().Be(tramos);
        var stored = await host.StoredAsync();
        stored.TramosJson.Should().Be(tramos);
        stored.MensajeDetalle.Should().BeNull();
        stored.OverrideExpira.Should().Be(expira);
        stored.OverrideReason.Should().BeNull();
        (await host.Push.WaitForCallAsync()).Should().Be(
            new PushCall(NivelAlerta.Cerrado, "🔴 Carretera Cerrada", null, null));
    }

    [Fact]
    public async Task PutEstado_Libre_SendsNoPush()
    {
        using var host = await RoadHost.StartAsync(Seeded());

        (await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/estado", UserRole.SuperAdmin, new { nivelAlerta = 1 }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await host.StoredAsync()).NivelAlerta.Should().Be(NivelAlerta.Libre);
        await host.Push.AssertNoCallsAsync();
    }

    // ── PUT tramos ───────────────────────────────────────────

    [Theory]
    [InlineData("/api/carretera/tramos")]
    [InlineData("/api/v1/carretera/tramos")]
    public async Task PutTramos_MergesZones_RecomputesGeneralLevel_AndSendsPush(string url)
    {
        using var host = await RoadHost.StartAsync(Seeded());
        var before = DateTime.UtcNow;

        var response = await host.SendAsync(HttpMethod.Put, url, UserRole.SuperAdmin, new
        {
            tramos = new object[]
            {
                new { zona = "sc-la-guardia", nivelAlerta = 1, mensaje = (string?)null },
                new { zona = "bermejo-cuevas", nivelAlerta = 2, mensaje = "Neblina" },
                new { zona = "cuevas-samaipata", nivelAlerta = 2, mensaje = "Lluvia" }
            },
            mensajeGeneral = "Precaución en la ruta",
            manualOverrideEnabled = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        if (url == "/api/carretera/tramos")
        {
            AssertDeprecated(response, "/api/v1/carretera/tramos");
            host.Logs.Warnings("Samaipata.API.Controllers.CarreteraController").Should().Equal(
                "Deprecated route PUT /api/carretera/tramos called; use /api/v1/carretera/tramos instead");
        }

        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal(ResponseProperties);
        json.GetProperty("nivelAlertaGeneral").GetInt32().Should().Be(2);
        json.GetProperty("mensajeGeneral").GetString().Should().Be("Precaución en la ruta");
        json.GetProperty("actualizadoPor").GetString().Should().Be("SuperAdmin@samaipata.test");
        var tramos = json.GetProperty("tramos").EnumerateArray().ToList();
        tramos.Select(t => t.GetProperty("zona").GetString()).Should().Equal(ZonaOrder);
        tramos.Select(t => t.GetProperty("nivelAlerta").GetInt32()).Should().Equal(1, 1, 1, 1, 2, 2);
        tramos[4].GetProperty("mensaje").GetString().Should().Be("Neblina");
        tramos[5].GetProperty("mensaje").GetString().Should().Be("Lluvia");

        var stored = await host.StoredAsync();
        stored.TramosJson.Should().Be(
            "{\"sc-la-guardia\":{\"NivelAlerta\":1,\"Mensaje\":null}," +
            "\"zona-desconocida\":{\"NivelAlerta\":2,\"Mensaje\":\"x\"}," +
            "\"bermejo-cuevas\":{\"NivelAlerta\":2,\"Mensaje\":\"Neblina\"}," +
            "\"cuevas-samaipata\":{\"NivelAlerta\":2,\"Mensaje\":\"Lluvia\"}}");
        stored.NivelAlerta.Should().Be(NivelAlerta.Precaucion);
        stored.MensajeDetalle.Should().Be("Precaución en la ruta");
        stored.ActualizadoPor.Should().Be("SuperAdmin@samaipata.test");
        stored.FechaActualizacion.Should().BeOnOrAfter(before);
        stored.TieneOverrideManual.Should().BeTrue();
        stored.OverridePor.Should().Be("SuperAdmin@samaipata.test");
        stored.OverrideFecha.Should().BeOnOrAfter(before);
        stored.OverrideNivel.Should().Be(NivelAlerta.Precaucion);
        stored.OverrideZona.Should().Be("cuevas-samaipata");
        stored.OverrideReason.Should().Be("Precaución en la ruta");
        stored.OverrideExpira.Should().BeCloseTo(DateTime.UtcNow.AddHours(6), TimeSpan.FromMinutes(1));

        (await host.Push.WaitForCallAsync()).Should().Be(
            new PushCall(NivelAlerta.Precaucion, "🟡 Precaución en la Carretera", "Precaución en la ruta", "cuevas-samaipata"));
    }

    [Fact]
    public async Task PutTramos_AllLibre_KeepsMessage_UsesFirstZone_DisablesOverride_AndSendsNoPush()
    {
        var estado = Seeded();
        estado.TramosJson = null;
        estado.TieneOverrideManual = true;
        using var host = await RoadHost.StartAsync(estado);
        var expira = new DateTime(2031, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var response = await host.SendAsync(HttpMethod.Put, "/api/v1/carretera/tramos", UserRole.JefeTransito, new
        {
            tramos = new[] { new { zona = "el-torno-angostura", nivelAlerta = 1, mensaje = "Despejado" } },
            overrideReason = "Fin del derrumbe",
            overrideExpiresAt = expira
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await JsonAsync(response);
        json.GetProperty("nivelAlertaGeneral").GetInt32().Should().Be(1);
        json.GetProperty("mensajeGeneral").GetString().Should().Be("Cerrado por derrumbe");

        var stored = await host.StoredAsync();
        stored.TramosJson.Should().Be("{\"el-torno-angostura\":{\"NivelAlerta\":1,\"Mensaje\":\"Despejado\"}}");
        stored.NivelAlerta.Should().Be(NivelAlerta.Libre);
        stored.MensajeDetalle.Should().Be("Cerrado por derrumbe");
        stored.TieneOverrideManual.Should().BeFalse();
        stored.OverrideZona.Should().Be("el-torno-angostura");
        stored.OverrideNivel.Should().BeNull();
        stored.OverrideReason.Should().Be("Fin del derrumbe");
        stored.OverrideExpira.Should().Be(expira);
        await host.Push.AssertNoCallsAsync();
    }

    [Theory]
    [InlineData("/api/carretera/tramos", 7)]
    [InlineData("/api/carretera/tramos", 0)]
    [InlineData("/api/v1/carretera/tramos", 7)]
    [InlineData("/api/v1/carretera/tramos", -1)]
    public async Task PutTramos_OutOfRangeNivel_Returns400ValidationProblem_AndLeavesStateUnchanged(string url, int nivel)
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.SendAsync(HttpMethod.Put, url, UserRole.JefeTransito, new
        {
            tramos = new[]
            {
                new { zona = "sc-la-guardia", nivelAlerta = 2, mensaje = "ok" },
                new { zona = "bermejo-cuevas", nivelAlerta = nivel, mensaje = "?" }
            }
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal("title", "status", "errors");
        PropertyNames(json.GetProperty("errors")).Should().Equal("Tramos[1].NivelAlerta");
        json.GetProperty("errors").GetProperty("Tramos[1].NivelAlerta").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("El nivel de alerta debe ser 1 (Libre), 2 (Precaución) o 3 (Cerrado)");
        if (url == "/api/carretera/tramos")
            AssertDeprecated(response, "/api/v1/carretera/tramos");

        await AssertSeededUnchangedAsync(host);
        await host.Push.AssertNoCallsAsync();
    }

    [Theory]
    [InlineData("/api/carretera/tramos", false)]
    [InlineData("/api/carretera/tramos", true)]
    [InlineData("/api/v1/carretera/tramos", false)]
    [InlineData("/api/v1/carretera/tramos", true)]
    public async Task PutTramos_EmptyList_Returns400ValidationProblem_AndLeavesStateUnchanged(string url, bool withStoredTramos)
    {
        var estado = Seeded();
        if (!withStoredTramos) estado.TramosJson = null;
        using var host = await RoadHost.StartAsync(estado);

        var response = await host.SendAsync(HttpMethod.Put, url, UserRole.JefeTransito,
            new { tramos = Array.Empty<object>(), mensajeGeneral = "nada" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var json = await JsonAsync(response);
        PropertyNames(json).Should().Equal("title", "status", "errors");
        PropertyNames(json.GetProperty("errors")).Should().Equal("Tramos");
        json.GetProperty("errors").GetProperty("Tramos").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("Debe enviar al menos un tramo");
        var stored = await host.StoredAsync();
        stored.Should().BeEquivalentTo(estado, o => o.Excluding(e => e.OverrideEstaActivo));
        await host.Push.AssertNoCallsAsync();
    }

    // ── ABC routes ───────────────────────────────────────────

    [Fact]
    public async Task SyncStatus_ReportsTheWorkerState()
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var initial = await JsonAsync(await host.SendAsync(HttpMethod.Get, "/api/v1/carretera/abc/sync-status", UserRole.JefeTransito));
        PropertyNames(initial).Should().Equal(SyncStatusProperties);
        initial.GetProperty("available").GetBoolean().Should().BeFalse();
        initial.GetProperty("lastAttemptUtc").ValueKind.Should().Be(JsonValueKind.Null);
        initial.GetProperty("lastSuccessUtc").ValueKind.Should().Be(JsonValueKind.Null);
        initial.GetProperty("lastError").ValueKind.Should().Be(JsonValueKind.Null);
        initial.GetProperty("consecutiveFailures").GetInt32().Should().Be(0);
        initial.GetProperty("nextAttemptUtc").ValueKind.Should().Be(JsonValueKind.Null);

        var status = host.App.Services.GetRequiredService<AbcSyncStatus>();
        status.RecordSuccess(new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc));
        status.RecordFailure(new DateTime(2026, 3, 1, 10, 15, 0, DateTimeKind.Utc), "ABC exige captcha (HTTP 403)");
        status.SetNextAttempt(new DateTime(2026, 3, 1, 10, 45, 0, DateTimeKind.Utc));

        var response = await host.SendAsync(HttpMethod.Get, "/api/v1/carretera/abc/sync-status", UserRole.SuperAdmin);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(
            "{\"available\":false,\"lastAttemptUtc\":\"2026-03-01T10:15:00Z\",\"lastSuccessUtc\":\"2026-03-01T10:00:00Z\"," +
            "\"lastError\":\"ABC exige captcha (HTTP 403)\",\"consecutiveFailures\":1,\"nextAttemptUtc\":\"2026-03-01T10:45:00Z\"}");
    }

    [Theory]
    [InlineData("/api/v1/carretera/abc/estado")]
    [InlineData("/api/v1/carretera/abc/geojson")]
    public async Task AbcProxy_Unavailable_Returns503(string url)
    {
        using var host = await RoadHost.StartAsync(Seeded());

        var response = await host.Client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadAsStringAsync()).Should().Be("{\"error\":\"Servicio ABC no disponible\"}");
    }

    [Theory]
    [InlineData("/api/v1/carretera/abc/estado", "application/json")]
    [InlineData("/api/v1/carretera/abc/geojson", "application/geo+json")]
    public async Task AbcProxy_Available_PassesTheDataThrough(string url, string mediaType)
    {
        using var host = await RoadHost.StartAsync(Seeded());
        host.Abc.Data = JsonSerializer.Deserialize<JsonElement>("{\"type\":\"FeatureCollection\",\"features\":[]}");

        var response = await host.Client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be(mediaType);
        (await response.Content.ReadAsStringAsync()).Should().Be("{\"type\":\"FeatureCollection\",\"features\":[]}");
    }

    // ── helpers ──────────────────────────────────────────────

    private static EstadoCarretera Seeded() => new()
    {
        Id = 1,
        NivelAlerta = NivelAlerta.Cerrado,
        MensajeDetalle = "Cerrado por derrumbe",
        FechaActualizacion = Fecha,
        ActualizadoPor = "abc-sync",
        TramosJson = StoredTramos
    };

    private static async Task AssertSeededUnchangedAsync(RoadHost host)
    {
        var stored = await host.StoredAsync();
        stored.Should().BeEquivalentTo(Seeded(), o => o.Excluding(e => e.OverrideEstaActivo));
    }

    private static void AssertDeprecated(HttpResponseMessage response, string successor)
    {
        response.Headers.GetValues("Deprecation").Should().Equal("true");
        response.Headers.GetValues("Link").Should().Equal($"<{successor}>; rel=\"successor-version\"");
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private sealed record PushCall(NivelAlerta Nivel, string Titulo, string? Cuerpo, string? Zona);

    private sealed class RecordingPush : IPushNotificationService
    {
        private readonly ConcurrentQueue<PushCall> _calls = new();

        public Task<int> SendRoadAlertAsync(NivelAlerta nivel, string titulo, string? cuerpo, string? zona = null)
        {
            _calls.Enqueue(new PushCall(nivel, titulo, cuerpo, zona));
            return Task.FromResult(1);
        }

        public Task<int> SendTestNotificationAsync() => Task.FromResult(0);

        /// <summary>Waits for the fire-and-forget alert and returns it; exactly one is expected.</summary>
        public async Task<PushCall?> WaitForCallAsync()
        {
            for (var i = 0; i < 100 && _calls.IsEmpty; i++)
                await Task.Delay(50);
            await Task.Delay(100);
            _calls.Should().HaveCount(1);
            return _calls.TryPeek(out var call) ? call : null;
        }

        public async Task AssertNoCallsAsync()
        {
            await Task.Delay(300);
            _calls.Should().BeEmpty();
        }
    }

    private sealed class FakeAbcClient : IAbcCarreteraClient
    {
        public object? Data { get; set; }

        public Task<object?> GetEstadoAsync() => Task.FromResult(Data);

        public Task<object?> GetGeoJsonRuta7Async() => Task.FromResult(Data);
    }

    private sealed class LogSink : ILoggerProvider
    {
        private readonly ConcurrentQueue<(string Category, LogLevel Level, string Message)> _entries = new();

        public IEnumerable<string> Warnings(string category) =>
            _entries.Where(e => e.Category == category && e.Level == LogLevel.Warning).Select(e => e.Message).ToList();

        public ILogger CreateLogger(string categoryName) => new SinkLogger(this, categoryName);

        public void Dispose()
        {
        }

        private sealed class SinkLogger(LogSink sink, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                sink._entries.Enqueue((category, logLevel, formatter(state, exception)));
        }
    }

    private sealed class RoadHost : IDisposable
    {
        private readonly SamaipataApiFactory _factory;

        private RoadHost(SamaipataApiFactory factory, WebApplicationFactory<Program> app, RecordingPush push,
            FakeAbcClient abc, LogSink logs)
        {
            _factory = factory;
            App = app;
            Push = push;
            Abc = abc;
            Logs = logs;
            Client = app.CreateClient();
        }

        public WebApplicationFactory<Program> App { get; }

        public HttpClient Client { get; }

        public RecordingPush Push { get; }

        public FakeAbcClient Abc { get; }

        public LogSink Logs { get; }

        public static async Task<RoadHost> StartAsync(EstadoCarretera? seed)
        {
            var push = new RecordingPush();
            var abc = new FakeAbcClient();
            var logs = new LogSink();
            var factory = new SamaipataApiFactory();
            var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPushNotificationService>();
                services.AddSingleton<IPushNotificationService>(push);
                services.RemoveAll<IAbcCarreteraClient>();
                services.AddSingleton<IAbcCarreteraClient>(abc);
                services.AddSingleton<ILoggerProvider>(logs);
            }));
            var host = new RoadHost(factory, app, push, abc, logs);

            if (seed is not null)
            {
                using var scope = app.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                context.EstadoCarretera.Add(seed);
                await context.SaveChangesAsync();
            }

            return host;
        }

        public async Task<EstadoCarretera> StoredAsync()
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await context.EstadoCarretera.AsNoTracking().SingleAsync();
        }

        public async Task UpdateStoredAsync(Action<EstadoCarretera> change)
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            change(await context.EstadoCarretera.SingleAsync());
            await context.SaveChangesAsync();
        }

        public Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role, object? body = null) =>
            SendRawAsync(method, url, role, body is null ? null : JsonSerializer.Serialize(body));

        public async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, UserRole role, string? body)
        {
            string token;
            using (var scope = App.Services.CreateScope())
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
            if (body is not null)
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            return await Client.SendAsync(request);
        }

        public void Dispose()
        {
            Client.Dispose();
            App.Dispose();
            _factory.Dispose();
        }
    }
}
