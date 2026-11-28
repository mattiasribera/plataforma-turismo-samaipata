using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Checks on PostgreSQL that GET /api/offline/bundle/{zona} filters the alerts by zone: zonaAfectada is matched
/// case-insensitively like names, alerts of other zones are left out, alerts without a zone are in every zone and
/// do not make an unknown zone answer 200. Skipped unless <see cref="PostgresApiFactory.ConnectionStringVariable"/>
/// points at a throwaway PostGIS database.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class OfflinePostgresCharacterizationTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public OfflinePostgresCharacterizationTests(PostgresApiFactory factory)
    {
        // The host is built lazily on first use, so a skipped run never touches a database.
        _factory = factory;
    }

    [PostgresFact]
    public async Task Bundle_FiltersAlertasByZona_KeepsGlobalAlertas()
    {
        var tag = NewTag();
        await SeedAsync(
            Alerta($"Zona {tag}", $"Ruta {tag.ToUpperInvariant()} km 3"),
            Alerta($"Otra {tag}", "Otra zona"),
            Alerta($"Global {tag}", null),
            Alerta($"Vacia {tag}", ""));

        using var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/offline/bundle/{tag}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("alertas").EnumerateArray()
            .Select(a => a.GetProperty("titulo").GetString())
            .Where(t => t!.EndsWith(tag))
            .Should().BeEquivalentTo($"Zona {tag}", $"Global {tag}", $"Vacia {tag}");

        var unknown = await client.GetAsync($"/api/offline/bundle/zzNada{tag}");
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static AlertaLocal Alerta(string titulo, string? zona) => new()
    {
        Id = Guid.NewGuid(),
        Titulo = titulo,
        Descripcion = "d",
        Tipo = TipoAlerta.Lluvia,
        Severidad = SeveridadAlerta.Info,
        ZonaAfectada = zona,
        Activa = true,
    };

    private async Task SeedAsync(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
