using System.Net;
using System.Net.Http.Headers;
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
/// Characterizes every /api/v1/ruta-rn7 route over the real HTTP pipeline: status codes, JSON shape
/// (property names and order), exact coordinate text, versioning (409), revision writes, error bodies and
/// authorization. Written against the pre-refactor controller; expected values must not change when the
/// vertical moves to Application handlers.
/// </summary>
public sealed class RutaTramoEndpointCharacterizationTests : IClassFixture<SamaipataApiFactory>
{
    private const string Route = "/api/v1/ruta-rn7";

    private static readonly string[] SegmentProperties =
        ["id", "zonaId", "label", "orden", "coordenadasJson", "version", "createdAt", "updatedAt", "updatedBy"];

    private static readonly string[] RevisionProperties =
        ["version", "label", "orden", "pointCount", "createdAt", "createdBy"];

    // Full-precision doubles that must come back bit-for-bit in the legacy text format.
    private const string PreciseLine = "[[-18.174517123456788, -63.87408998765432], [-18.1747330000001, -63.8735380000002], [-18.2, -63.9]]";

    private readonly SamaipataApiFactory _factory;
    private readonly HttpClient _client;

    public RutaTramoEndpointCharacterizationTests(SamaipataApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ── GET /api/v1/ruta-rn7 ─────────────────────────────────

    [Fact]
    public async Task Get_Anonymous_Returns200_OrderedByOrdenThenZonaId_InLegacyShape()
    {
        var tag = NewTag();
        await SeedAsync($"{tag}-c", 2, PreciseLine);
        await SeedAsync($"{tag}-b", 1, PreciseLine);
        await SeedAsync($"{tag}-a", 2, PreciseLine);

        var response = await _client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
        var mine = json.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("zonaId").GetString()!.StartsWith(tag, StringComparison.Ordinal))
            .ToList();
        mine.Select(e => e.GetProperty("zonaId").GetString()).Should().Equal($"{tag}-b", $"{tag}-a", $"{tag}-c");

        var item = mine[0];
        PropertyNames(item).Should().Equal(SegmentProperties);
        item.GetProperty("id").GetString().Should().Be($"{tag}-b");
        item.GetProperty("label").GetString().Should().Be($"{tag}-b");
        item.GetProperty("orden").GetInt32().Should().Be(1);
        item.GetProperty("coordenadasJson").GetString().Should().Be(PreciseLine);
        item.GetProperty("version").GetInt32().Should().Be(1);
        item.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("updatedBy").ValueKind.Should().Be(JsonValueKind.Null);
    }

    // ── PUT /api/v1/ruta-rn7/{zonaId} ────────────────────────

    [Fact]
    public async Task Upsert_Anonymous_Returns401()
    {
        var response = await _client.PutAsync($"{Route}/{NewTag()}", JsonBody(UpsertBody(0)));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(UserRole.Viewer)]
    [InlineData(UserRole.Editor)]
    [InlineData(UserRole.Moderador)]
    public async Task Upsert_NotRoadAdmin_Returns403(UserRole role)
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{NewTag()}", role, UpsertBody(0));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.JefeTransito)]
    public async Task Upsert_Create_Returns200_WithSegment_AndWritesFirstRevision(UserRole role)
    {
        var zonaId = NewTag();
        var before = DateTime.UtcNow.AddSeconds(-1);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{zonaId}", role,
            $$"""{"label":"  A → B  ","orden":7,"version":0,"coordenadas":{{PreciseLine}}}""");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        PropertyNames(item).Should().Equal(SegmentProperties);
        item.GetProperty("id").GetString().Should().Be(zonaId);
        item.GetProperty("zonaId").GetString().Should().Be(zonaId);
        item.GetProperty("label").GetString().Should().Be("A → B");
        item.GetProperty("orden").GetInt32().Should().Be(7);
        item.GetProperty("coordenadasJson").GetString().Should().Be(PreciseLine);
        item.GetProperty("version").GetInt32().Should().Be(1);
        item.GetProperty("createdAt").GetDateTime().ToUniversalTime().Should().BeOnOrAfter(before);
        item.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("updatedBy").GetString().Should().Be(Email(role));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var revision = await db.RoadSegmentRevisions.SingleAsync(r => r.ZonaId == zonaId);
        revision.Version.Should().Be(1);
        revision.Label.Should().Be("A → B");
        revision.Orden.Should().Be(7);
        revision.CreatedBy.Should().Be(Email(role));
        RoadSegment.ToLatLngJson(revision.Geom).Should().Be(PreciseLine);
    }

    [Fact]
    public async Task Upsert_UpdateWithMatchingVersion_BumpsVersion_SetsUpdatedFields_AndAppendsRevision()
    {
        var zonaId = NewTag();
        await SeedAsync(zonaId, 1, PreciseLine);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{zonaId}", UserRole.JefeTransito,
            """{"label":"Nuevo","orden":3,"version":1,"coordenadas":[[-18.3, -63.7], [-18.4, -63.6]]}""");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        item.GetProperty("version").GetInt32().Should().Be(2);
        item.GetProperty("label").GetString().Should().Be("Nuevo");
        item.GetProperty("orden").GetInt32().Should().Be(3);
        item.GetProperty("coordenadasJson").GetString().Should().Be("[[-18.3, -63.7], [-18.4, -63.6]]");
        item.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.String);
        item.GetProperty("updatedBy").GetString().Should().Be(Email(UserRole.JefeTransito));

        var revisions = await GetRevisionsAsync(zonaId);
        revisions.Select(r => r.GetProperty("version").GetInt32()).Should().Equal(2, 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Upsert_VersionMismatch_Returns409_WithCurrentVersion_AndChangesNothing(int staleVersion)
    {
        var zonaId = NewTag();
        await SeedAsync(zonaId, 1, PreciseLine);

        var response = await SendAsync(HttpMethod.Put, $"{Route}/{zonaId}", UserRole.SuperAdmin, UpsertBody(staleVersion));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"message":"The segment was changed by someone else.","currentVersion":1}""");
        (await GetSegmentAsync(zonaId)).Version.Should().Be(1);
    }

    [Fact]
    public async Task Upsert_CreateWithNonZeroVersion_Returns409_WithCurrentVersionZero()
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{NewTag()}", UserRole.SuperAdmin, UpsertBody(1));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync())
            .Should().Be("""{"message":"The segment was changed by someone else.","currentVersion":0}""");
    }

    [Theory]
    [InlineData("Bad_Id", """{"label":"A","orden":1,"version":0,"coordenadas":[[-18.1,-63.8],[-18.2,-63.9]]}""", "zonaId must be 1-64 lowercase letters, digits or dashes.")]
    [InlineData("ok-id", """{"label":"  ","orden":1,"version":0,"coordenadas":[[-18.1,-63.8],[-18.2,-63.9]]}""", "label is required (max 200 characters).")]
    [InlineData("ok-id", """{"label":"A","orden":1,"version":0,"coordenadas":[[-18.1,-63.8]]}""", "A segment needs at least 2 points.")]
    [InlineData("ok-id", """{"label":"A","orden":1,"version":0}""", "A segment needs at least 2 points.")]
    [InlineData("ok-id", """{"label":"A","orden":1,"version":0,"coordenadas":[[-91,-63.8],[-18.2,-63.9]]}""", "Point 0 has an invalid latitude.")]
    [InlineData("ok-id", """{"label":"A","orden":1,"version":0,"coordenadas":[[-18.1,-63.8],[-18.2,-181]]}""", "Point 1 has an invalid longitude.")]
    [InlineData("ok-id", """{"label":"A","orden":1,"version":0,"coordenadas":[[-18.1,-63.8,1],[-18.2,-63.9]]}""", "Point 0 must be [lat, lng].")]
    public async Task Upsert_InvalidInput_Returns400_WithPlainTextMessage(string zonaId, string body, string expected)
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{zonaId}", UserRole.SuperAdmin, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
        (await response.Content.ReadAsStringAsync()).Should().Be(expected);
    }

    [Fact]
    public async Task Upsert_EmptyBody_Returns400()
    {
        var response = await SendAsync(HttpMethod.Put, $"{Route}/{NewTag()}", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── PUT /api/v1/ruta-rn7 (legacy bulk) ───────────────────

    [Fact]
    public async Task Bulk_Anonymous_Returns401_AndEditor_Returns403()
    {
        var body = $$"""[{"zonaId":"{{NewTag()}}","label":"A","coordenadasJson":"[[-18.1, -63.8], [-18.2, -63.9]]"}]""";

        (await _client.PutAsync(Route, JsonBody(body))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(HttpMethod.Put, Route, UserRole.Editor, body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Bulk_EmptyList_Returns400_WithMessage()
    {
        var response = await SendAsync(HttpMethod.Put, Route, UserRole.SuperAdmin, "[]");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Be("Se requiere al menos un tramo");
    }

    [Fact]
    public async Task Bulk_DuplicateZonaId_Returns400_WithMessage()
    {
        var id = NewTag();
        var body = $$"""
            [{"zonaId":"{{id}}","label":"A","coordenadasJson":"[[-18.1, -63.8], [-18.2, -63.9]]"},
             {"zonaId":"{{id}}","label":"B","coordenadasJson":"[[-18.1, -63.8], [-18.2, -63.9]]"}]
            """;

        var response = await SendAsync(HttpMethod.Put, Route, UserRole.SuperAdmin, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Be("Duplicate zonaId in payload.");
    }

    [Fact]
    public async Task Bulk_InvalidItem_Returns400_WithIndexedMessage_AndWritesNothing()
    {
        var tag = NewTag();
        await SeedAsync($"{tag}-a", 1, PreciseLine);
        var body = $$"""
            [{"zonaId":"{{tag}}-a","label":"Editado","coordenadasJson":"[[-18.15, -63.8], [-18.2, -63.9]]"},
             {"zonaId":"{{tag}}-b","label":"B","coordenadasJson":"not json"}]
            """;

        var response = await SendAsync(HttpMethod.Put, Route, UserRole.SuperAdmin, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync())
            .Should().Be($"Item 1 ({tag}-b): Coordinates must be a JSON array of [lat, lng] pairs.");
        (await GetSegmentAsync($"{tag}-a")).Version.Should().Be(1);
    }

    [Fact]
    public async Task Bulk_UpsertsByPosition_KeepsUnchangedAndAbsent_AndReturnsFullOrderedList()
    {
        var tag = NewTag();
        await SeedAsync($"{tag}-a", 1, PreciseLine);
        await SeedAsync($"{tag}-keep", 2, PreciseLine);
        await SeedAsync($"{tag}-same", 2, PreciseLine);
        var body = $$"""
            [{"zonaId":"{{tag}}-new","label":"Nuevo","coordenadasJson":"[[-18.5, -63.5], [-18.6, -63.6]]"},
             {"zonaId":"{{tag}}-same","label":"{{tag}}-same","coordenadasJson":"{{PreciseLine}}"},
             {"zonaId":"{{tag}}-a","label":"  A editado  ","coordenadasJson":"[[-18.15, -63.8], [-18.2, -63.9]]"}]
            """;

        var response = await SendAsync(HttpMethod.Put, Route, UserRole.JefeTransito, body);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var mine = json.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("zonaId").GetString()!.StartsWith(tag, StringComparison.Ordinal))
            .ToList();
        PropertyNames(mine[0]).Should().Equal(SegmentProperties);
        mine.Select(e => (e.GetProperty("zonaId").GetString(), e.GetProperty("orden").GetInt32(), e.GetProperty("version").GetInt32()))
            .Should().Equal(
                ($"{tag}-new", 1, 1),
                ($"{tag}-keep", 2, 1),
                ($"{tag}-same", 2, 1),
                ($"{tag}-a", 3, 2));
        mine[3].GetProperty("label").GetString().Should().Be("A editado");
        mine[3].GetProperty("updatedBy").GetString().Should().Be(Email(UserRole.JefeTransito));
        mine[2].GetProperty("coordenadasJson").GetString().Should().Be(PreciseLine);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await db.RoadSegmentRevisions.CountAsync(r => r.ZonaId == $"{tag}-same")).Should().Be(1);
        (await db.RoadSegmentRevisions.CountAsync(r => r.ZonaId == $"{tag}-a")).Should().Be(2);
        (await db.RoadSegmentRevisions.CountAsync(r => r.ZonaId == $"{tag}-new")).Should().Be(1);
    }

    // ── GET /api/v1/ruta-rn7/{zonaId}/revisions ──────────────

    [Fact]
    public async Task Revisions_Anonymous_Returns401_AndEditor_Returns403()
    {
        (await _client.GetAsync($"{Route}/x/revisions")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(HttpMethod.Get, $"{Route}/x/revisions", UserRole.Editor, null)).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Revisions_Unknown_Returns404()
    {
        var response = await SendAsync(HttpMethod.Get, $"{Route}/{NewTag()}/revisions", UserRole.SuperAdmin, null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Revisions_ListNewestFirst_WithoutGeometry()
    {
        var zonaId = NewTag();
        await SeedAsync(zonaId, 4, PreciseLine);
        await SendAsync(HttpMethod.Put, $"{Route}/{zonaId}", UserRole.SuperAdmin, UpsertBody(1));

        var revisions = await GetRevisionsAsync(zonaId);

        revisions.Should().HaveCount(2);
        PropertyNames(revisions[0]).Should().Equal(RevisionProperties);
        revisions[0].GetProperty("version").GetInt32().Should().Be(2);
        revisions[0].GetProperty("pointCount").GetInt32().Should().Be(2);
        revisions[0].GetProperty("createdBy").GetString().Should().Be(Email(UserRole.SuperAdmin));
        revisions[1].GetProperty("version").GetInt32().Should().Be(1);
        revisions[1].GetProperty("label").GetString().Should().Be(zonaId);
        revisions[1].GetProperty("orden").GetInt32().Should().Be(4);
        revisions[1].GetProperty("pointCount").GetInt32().Should().Be(3);
        revisions[1].GetProperty("createdBy").ValueKind.Should().Be(JsonValueKind.Null);
    }

    // ── helpers ──────────────────────────────────────────────

    private static string NewTag() => $"zq{Guid.NewGuid():N}"[..14];

    private static string Email(UserRole role) => $"{role}@samaipata.test";

    private static string UpsertBody(int version) =>
        $$"""{"label":"A → B","orden":1,"version":{{version}},"coordenadas":[[-18.1,-63.8],[-18.2,-63.9]]}""";

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static IEnumerable<string> PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToList();

    private async Task<List<JsonElement>> GetRevisionsAsync(string zonaId)
    {
        var response = await SendAsync(HttpMethod.Get, $"{Route}/{zonaId}/revisions", UserRole.SuperAdmin, null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
    }

    private async Task<RoadSegment> GetSegmentAsync(string zonaId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.RoadSegments.AsNoTracking().SingleAsync(s => s.ZonaId == zonaId);
    }

    private async Task SeedAsync(string zonaId, int orden, string coordenadasJson)
    {
        RoadSegment.TryCreateGeometryFromJson(coordenadasJson, out var line).Should().BeNull();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.RoadSegments.Add(new RoadSegment
        {
            ZonaId = zonaId, Label = zonaId, Orden = orden, Geom = line!, Version = 1, CreatedAt = DateTime.UtcNow
        });
        db.RoadSegmentRevisions.Add(new RoadSegmentRevision
        {
            ZonaId = zonaId, Version = 1, Label = zonaId, Orden = orden, Geom = (NetTopologySuite.Geometries.LineString)line!.Copy(),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, UserRole role, string? body)
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(new Usuario
            {
                Id = Guid.NewGuid(),
                Email = Email(role),
                Nombre = $"Test {role}",
                Rol = role,
                EsActivo = true,
            });
        }

        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null)
            request.Content = JsonBody(body);
        else if (method == HttpMethod.Put)
            request.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");
        return await _client.SendAsync(request);
    }
}
