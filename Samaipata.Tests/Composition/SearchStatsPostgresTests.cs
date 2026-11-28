using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Search analytics against a real PostgreSQL database: a public search records nothing, a finished search logged
/// through POST /api/buscar/log with results records one BusquedasRegistradas row, and /api/buscar/stats groups
/// those rows (and the failed searches) by term. The database is shared by the Postgres collection, so the seeded
/// terms are unique and their counts are far above anything the other tests record.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class SearchStatsPostgresTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public SearchStatsPostgresTests(PostgresApiFactory factory)
    {
        // The host is built lazily on first use, so a skipped run never touches a database.
        _factory = factory;
    }

    [PostgresFact]
    public async Task Buscar_WithHits_RecordsNothing_TheLoggedSearchesAreRecordedNormalized()
    {
        var tag = NewTag();
        await SeedAsync(new Atractivo { Id = Guid.NewGuid(), Nombre = $"Mirador {tag}", Slug = $"slug-{Guid.NewGuid():N}" });
        using var client = _factory.CreateClient();

        (await client.GetAsync($"/api/buscar?q={tag}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await RecordedAsync(tag)).Should().BeEmpty();

        (await LogAsync(client, $" {tag.ToUpperInvariant()} ", 1)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LogAsync(client, tag, 1)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var rows = await RecordedAsync(tag);
        rows.Should().HaveCount(2).And.OnlyContain(r => r.TotalResultados == 1 && r.CreatedBy == null);
    }

    [PostgresFact]
    public async Task Stats_GroupsRecordedAndFailedSearchesByTerm_OrderedByCount()
    {
        var tag = NewTag();
        var first = $"{tag}-a";
        var second = $"{tag}-b";
        var deleted = $"{tag}-deleted";
        await SeedAsync(
            Enumerable.Range(0, 60).Select(_ => Recorded(first))
                .Concat(Enumerable.Range(0, 55).Select(_ => Recorded(second)))
                .Concat(Enumerable.Range(0, 70).Select(_ => Recorded(deleted, isDeleted: true)))
                .Cast<object>()
                .Append(new BusquedaFallida { Termino = $"{tag}-x", Conteo = 100_000 })
                .Append(new BusquedaFallida { Termino = $"{tag}-y", Conteo = 90_000, Atendida = true })
                .ToArray());

        var root = await GetStatsAsync("/api/buscar/stats?limit=2");

        Terms(root, "topBusquedas").Should().Equal((first, 60), (second, 55));
        Terms(root, "topSinResultados").Should().Equal(($"{tag}-x", 100_000), ($"{tag}-y", 90_000));
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static BusquedaRegistro Recorded(string termino, bool isDeleted = false) =>
        new() { Termino = termino, TotalResultados = 1, IsDeleted = isDeleted, DeletedAt = isDeleted ? DateTime.UtcNow : null };

    private static List<(string?, int)> Terms(JsonElement root, string property) =>
        root.GetProperty(property).EnumerateArray()
            .Select(t => (t.GetProperty("termino").GetString(), t.GetProperty("totalBusquedas").GetInt32()))
            .ToList();

    private static Task<HttpResponseMessage> LogAsync(HttpClient client, string termino, int resultadosCount) =>
        client.PostAsJsonAsync("/api/buscar/log", new { termino, resultadosCount });

    private async Task<List<BusquedaRegistro>> RecordedAsync(string termino)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.BusquedasRegistradas.AsNoTracking().Where(b => b.Termino == termino).ToListAsync();
    }

    private async Task<JsonElement> GetStatsAsync(string url)
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(),
                Email = "editor@samaipata.test",
                Nombre = "Test Editor",
                Rol = UserRole.Editor,
                EsActivo = true,
            });
        }

        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task SeedAsync(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
