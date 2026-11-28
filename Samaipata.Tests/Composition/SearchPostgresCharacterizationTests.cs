using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes the public search query (/api/buscar) against a real PostgreSQL database: ILIKE matching on
/// name/description, active/not-deleted filters, scoring, ordering, snippets with &lt;mark&gt;, limit clamping and
/// the JSON contract. Skipped unless <see cref="PostgresApiFactory.ConnectionStringVariable"/> points at a
/// throwaway PostGIS database. Written against the pre-refactor SearchService; the expected values must not
/// change when the query moves to Infrastructure.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class SearchPostgresCharacterizationTests : IClassFixture<PostgresApiFactory>
{
    private static readonly string[] ResultProperties = ["id", "tipo", "titulo", "snippet", "relevancia", "slug"];

    private readonly PostgresApiFactory _factory;

    public SearchPostgresCharacterizationTests(PostgresApiFactory factory)
    {
        // The host is built lazily on first use, so a skipped run never touches a database.
        _factory = factory;
    }

    [PostgresFact]
    public async Task Buscar_ScoresOrdersAndFiltersAcrossAtractivosAndServicios()
    {
        var tag = NewTag();
        var nameAndDesc = Atractivo($"Alpha {tag}", $"Ruta hacia {tag} en el valle");
        var nameOnly = Atractivo($"{tag} Beta", null);
        var descOnly = Servicio("Gamma", $"Cerca de {tag.ToUpperInvariant()}");
        var nameOnlyServicio = Servicio($"Delta {tag}", "");
        await SeedAsync(
            nameAndDesc, nameOnly, descOnly, nameOnlyServicio,
            Atractivo($"Inactivo {tag}", null, esActivo: false),
            Servicio($"Borrado {tag}", null, isDeleted: true));

        var items = await SearchAsync($"%20{tag.ToUpperInvariant()}%20");

        foreach (var item in items) PropertyNames(item).Should().Equal(ResultProperties);
        items.Select(i => i.GetProperty("titulo").GetString())
            .Should().Equal($"Alpha {tag}", $"Delta {tag}", $"{tag} Beta", "Gamma");
        items.Select(i => i.GetProperty("relevancia").GetInt32()).Should().Equal(4, 3, 3, 1);
        items.Select(i => i.GetProperty("tipo").GetString()).Should().Equal("Atractivo", "Servicio", "Atractivo", "Servicio");

        items[0].GetProperty("id").GetGuid().Should().Be(nameAndDesc.Id);
        items[0].GetProperty("slug").GetString().Should().Be(nameAndDesc.Slug);
        // The <mark> keeps the case of the stored text, not of the query.
        items[0].GetProperty("snippet").GetString().Should().Be($"Ruta hacia <mark>{tag}</mark> en el valle");
        items[1].GetProperty("snippet").GetString().Should().Be("Sin descripción disponible.");
        items[2].GetProperty("snippet").GetString().Should().Be("Sin descripción disponible.");
        items[3].GetProperty("snippet").GetString().Should().Be($"Cerca de <mark>{tag.ToUpperInvariant()}</mark>");
    }

    [PostgresFact]
    public async Task Buscar_Snippet_WindowsAroundMatch_OrTruncatesTo120()
    {
        var tag = NewTag();
        var before = new string('a', 50);
        var after = new string('b', 100);
        var windowed = Atractivo($"Uno {tag}", $"{before}{tag}{after}");
        var longNoMatch = Servicio($"Dos {tag}", new string('c', 130));
        var shortNoMatch = Servicio($"Tres {tag}", "corta");
        await SeedAsync(windowed, longNoMatch, shortNoMatch);

        var items = await SearchAsync(tag);
        var byTitle = items.ToDictionary(i => i.GetProperty("titulo").GetString()!, i => i.GetProperty("snippet").GetString());

        // start = idx - 40 = 10; 80 chars from there, "..." on both sides.
        var description = $"{before}{tag}{after}";
        var expectedWindow = description.Substring(10, 80).Replace(tag, $"<mark>{tag}</mark>");
        byTitle[$"Uno {tag}"].Should().Be($"...{expectedWindow}...");
        byTitle[$"Dos {tag}"].Should().Be(new string('c', 120) + "...");
        byTitle[$"Tres {tag}"].Should().Be("corta");
    }

    [PostgresFact]
    public async Task Buscar_ClampsLimitBetween1And50()
    {
        var tag = NewTag();
        await SeedAsync(Enumerable.Range(0, 55).Select(i => Atractivo($"{tag} {i:D2}", null)).ToArray());

        (await SearchAsync(tag)).Should().HaveCount(10);
        (await SearchAsync(tag, "&limit=0")).Should().HaveCount(1);
        (await SearchAsync(tag, "&limit=-3")).Should().HaveCount(1);
        (await SearchAsync(tag, "&limit=7")).Should().HaveCount(7);
        (await SearchAsync(tag, "&limit=100")).Should().HaveCount(50);
    }

    [PostgresFact]
    public async Task Buscar_NoMatches_ReturnsEmptyArray()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/buscar?q={NewTag()}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("[]");
    }

    [PostgresFact]
    public async Task Buscar_LikeWildcardsInQuery_MatchLiterally()
    {
        var tag = NewTag();
        await SeedAsync(
            Atractivo($"{tag}x1y", "descripcion"),
            Atractivo($"{tag}%y", "descripcion"),
            Atractivo($"{tag}axb", "descripcion"),
            Atractivo($"{tag}a_b", "descripcion"),
            Atractivo($"{tag}cd", "descripcion"),
            Atractivo($"{tag}c\\d", "descripcion"));

        Titulos(await SearchAsync($"{tag}%25y")).Should().Equal($"{tag}%y");
        Titulos(await SearchAsync($"{tag}a_b")).Should().Equal($"{tag}a_b");
        Titulos(await SearchAsync($"{tag}c%5Cd")).Should().Equal($"{tag}c\\d");
    }

    [PostgresFact]
    public async Task Buscar_LikeWildcardsInServicioQuery_MatchLiterally()
    {
        var tag = NewTag();
        await SeedAsync(Servicio($"{tag}x1y", null), Servicio($"{tag}%y", null));

        Titulos(await SearchAsync($"{tag}%25y")).Should().Equal($"{tag}%y");
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static Atractivo Atractivo(string nombre, string? descripcion, bool esActivo = true) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        Descripcion = descripcion,
        EsActivo = esActivo,
    };

    private static Servicio Servicio(string nombre, string? descripcion, bool isDeleted = false) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        Descripcion = descripcion,
        IsDeleted = isDeleted,
        DeletedAt = isDeleted ? DateTime.UtcNow : null,
    };

    private static List<string?> Titulos(List<JsonElement> items) =>
        items.Select(i => i.GetProperty("titulo").GetString()).ToList();

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private async Task<List<JsonElement>> SearchAsync(string q, string extra = "")
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/buscar?q={q}{extra}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        var root = await response.Content.ReadFromJsonAsync<JsonElement>();
        return root.EnumerateArray().Select(e => e.Clone()).ToList();
    }

    private async Task SeedAsync(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
