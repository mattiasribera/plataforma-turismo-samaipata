using System.Net;
using System.Text.Json;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Commands;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Characterizes the parts of GET /api/servicios that only PostgreSQL can run: the ILIKE text search on name and
/// description (case-insensitive, <c>%</c>/<c>_</c> match literally, combined with the other filters and counted
/// before paging), page 0 (treated as page 1), destacados-first ordering on a boolean column and the restore of
/// images by their stored (microsecond) DeletedAt. Skipped unless
/// <see cref="PostgresApiFactory.ConnectionStringVariable"/> points at a throwaway PostGIS database. Written against
/// the pre-refactor ServicioService; the expected values must not change when the query moves to Infrastructure.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class ServiciosPostgresCharacterizationTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public ServiciosPostgresCharacterizationTests(PostgresApiFactory factory)
    {
        // The host is built lazily on first use, so a skipped run never touches a database.
        _factory = factory;
    }

    [PostgresFact]
    public async Task Search_MatchesNombreOrDescripcion_CaseInsensitive_WithFiltersAndPaging()
    {
        var tag = NewTag();
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"c-{tag}", Tipo = "Servicio" };
        await SeedAsync(
            categoria,
            Servicio($"Alpha {tag.ToUpperInvariant()}", null, categoria.Id),
            Servicio("Beta", $"cerca de {tag}", categoria.Id),
            Servicio("Gamma", "nada", categoria.Id),
            Servicio($"Delta {tag}", null, null),
            Servicio($"Inactivo {tag}", null, categoria.Id, esActivo: false));

        var all = await GetAsync($"/api/servicios?search={tag}&pageSize=50");
        Names(all).Should().Equal($"Alpha {tag.ToUpperInvariant()}", "Beta", $"Delta {tag}");
        all.GetProperty("metadata").GetProperty("totalCount").GetInt32().Should().Be(3);

        var filtered = await GetAsync($"/api/servicios?search={tag.ToUpperInvariant()}&categoria={categoria.Slug}&page=2&pageSize=1");
        Names(filtered).Should().Equal("Beta");
        filtered.GetProperty("metadata").GetRawText().Should().Be(
            "{\"totalCount\":2,\"pageSize\":1,\"currentPage\":2,\"totalPages\":2,\"hasNext\":false,\"hasPrevious\":true}");

        // % and _ are escaped, so they only match themselves.
        Names(await GetAsync($"/api/servicios?search={tag[..4]}%25{tag[6..]}&categoria={categoria.Slug}"))
            .Should().BeEmpty();
        Names(await GetAsync($"/api/servicios?search={tag[..4]}_{tag[5..]}&categoria={categoria.Slug}"))
            .Should().BeEmpty();
        Names(await GetAsync($"/api/servicios?search=%20%20&categoria={categoria.Slug}"))
            .Should().Equal($"Alpha {tag.ToUpperInvariant()}", "Beta", "Gamma");
    }

    [PostgresFact]
    public async Task Search_LikeWildcards_MatchLiterally()
    {
        var tag = NewTag();
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"c-{tag}", Tipo = "Servicio" };
        await SeedAsync(
            categoria,
            Servicio($"{tag}x1y", null, categoria.Id),
            Servicio($"{tag}%y", null, categoria.Id),
            Servicio($"{tag}axb", null, categoria.Id),
            Servicio("Otro", $"con {tag}a_b dentro", categoria.Id));

        Names(await GetAsync($"/api/servicios?search={tag}%25y&categoria={categoria.Slug}")).Should().Equal($"{tag}%y");
        Names(await GetAsync($"/api/servicios?search={tag}a_b&categoria={categoria.Slug}")).Should().Equal("Otro");
    }

    [PostgresFact]
    public async Task PageZero_IsTreatedAsPageOne()
    {
        var root = await GetAsync("/api/servicios?page=0");

        root.GetProperty("metadata").GetProperty("currentPage").GetInt32().Should().Be(1);
    }

    [PostgresFact]
    public async Task List_DestacadosFirst_ThenChosenSort()
    {
        var tag = NewTag();
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = $"Cat {tag}", Slug = $"c-{tag}", Tipo = "Servicio" };
        var destacado = Servicio("Beta", null, categoria.Id);
        destacado.EsDestacado = true;
        await SeedAsync(categoria, Servicio("Zeta", null, categoria.Id), destacado, Servicio("Alfa", null, categoria.Id));

        Names(await GetAsync($"/api/servicios?categoria={categoria.Slug}")).Should().Equal("Beta", "Alfa", "Zeta");
        Names(await GetAsync($"/api/servicios?categoria={categoria.Slug}&sortBy=nombre&sortDirection=desc"))
            .Should().Equal("Beta", "Zeta", "Alfa");
    }

    [PostgresFact]
    public async Task DeleteThenRestore_RestoresTheImagesDeletedWithTheServicio_NotOlderOnes()
    {
        var servicio = Servicio(NewTag(), null, null);
        var withServicio = new ServicioImagen { Id = Guid.NewGuid(), Url = "https://with" };
        var removedEarlier = new ServicioImagen
        {
            Id = Guid.NewGuid(), Url = "https://earlier", IsDeleted = true, DeletedAt = DateTime.UtcNow.AddMinutes(-5),
        };
        servicio.Imagenes = [withServicio, removedEarlier];
        await SeedAsync(servicio);

        using (var scope = _factory.Services.CreateScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new DeleteServicioCommand(servicio.Id))).Should().BeTrue();
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new RestoreServicioCommand(servicio.Id))).Should().BeTrue();
        }

        using var check = _factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var images = await db.ServicioImagenes.IgnoreQueryFilters().AsNoTracking()
            .Where(i => i.ServicioId == servicio.Id).ToDictionaryAsync(i => i.Id, i => i.IsDeleted);
        images.Should().BeEquivalentTo(new Dictionary<Guid, bool> { [withServicio.Id] = false, [removedEarlier.Id] = true });
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static Servicio Servicio(string nombre, string? descripcion, Guid? categoriaId, bool esActivo = true) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"slug-{Guid.NewGuid():N}",
        Descripcion = descripcion,
        CategoriaId = categoriaId,
        EsActivo = esActivo,
    };

    private static List<string?> Names(JsonElement root) =>
        root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("nombre").GetString()).ToList();

    private async Task<JsonElement> GetAsync(string url)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    private async Task SeedAsync(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
