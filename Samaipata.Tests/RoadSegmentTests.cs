using System.Reflection;
using System.Security.Claims;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Handlers;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests;

public class RoadSegmentGeometryTests
{
    [Fact]
    public void GoldenCopy_RoundTripsThroughLineStringAndLegacyJson_BitForBit()
    {
        var golden = GoldenRoadFile.Load();
        var roundTripped = new List<GoldenRoadSegment>();

        foreach (var segment in golden)
        {
            var latLng = segment.Coordinates.Select(c => (IReadOnlyList<double>)new[] { c.Lat, c.Lng }).ToList();
            RoadSegment.TryCreateGeometry(latLng, out var line).Should().BeNull();
            line!.SRID.Should().Be(4326);
            line.NumPoints.Should().Be(segment.Coordinates.Count);

            var json = RoadSegment.ToLatLngJson(line);
            RoadSegment.TryCreateGeometryFromJson(json, out var back).Should().BeNull();

            roundTripped.Add(segment with
            {
                Coordinates = back!.Coordinates.Select(c => (c.X, c.Y)).ToList()
            });
        }

        GoldenRoadFile.CanonicalSha256(roundTripped).Should().Be(GoldenRoadFile.CanonicalSha256(golden));
    }

    [Fact]
    public void ToLatLngJson_UsesTheLegacyTextFormat()
    {
        RoadSegment.TryCreateGeometryFromJson("[[-18.174517, -63.874089], [-18.174733, -63.873538]]", out var line);

        RoadSegment.ToLatLngJson(line!).Should().Be("[[-18.174517, -63.874089], [-18.174733, -63.873538]]");
        line!.Coordinates[0].X.Should().Be(-63.874089);
        line.Coordinates[0].Y.Should().Be(-18.174517);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[[-18.1, -63.8]]")]
    [InlineData("[[-91, -63.8], [-18.1, -63.9]]")]
    [InlineData("[[-18.1, -181], [-18.1, -63.9]]")]
    [InlineData("[[-18.1, -63.8, 5], [-18.1, -63.9]]")]
    [InlineData("not json")]
    [InlineData("")]
    public void TryCreateGeometryFromJson_RejectsInvalidInput(string json)
    {
        RoadSegment.TryCreateGeometryFromJson(json, out var line).Should().NotBeNull();
        line.Should().BeNull();
    }

    [Fact]
    public void TryCreateGeometry_RejectsNaNAndInfinity()
    {
        RoadSegment.TryCreateGeometry(new[] { new[] { double.NaN, -63.8 }, new[] { -18.1, -63.9 } }, out _)
            .Should().NotBeNull();
        RoadSegment.TryCreateGeometry(new[] { new[] { -18.1, double.PositiveInfinity }, new[] { -18.1, -63.9 } }, out _)
            .Should().NotBeNull();
    }
}

public class RoadSegmentControllerTests
{
    private const string Line2 = "[[-18.1, -63.8], [-18.2, -63.9]]";

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
    }

    private static IUnitOfWork CreateUnitOfWork(ApplicationDbContext context)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.RoadSegments).Returns(new RoadSegmentRepository(context));
        return uow.Object;
    }

    /// <summary>Dispatches the vertical's requests to the real handlers over the real repository.</summary>
    private static ISender CreateSender(ApplicationDbContext context)
    {
        var uow = CreateUnitOfWork(context);
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetRoadSegmentsQuery>(), It.IsAny<CancellationToken>()))
            .Returns<GetRoadSegmentsQuery, CancellationToken>((q, ct) => new GetRoadSegmentsHandler(uow).Handle(q, ct));
        sender.Setup(s => s.Send(It.IsAny<UpsertRoadSegmentCommand>(), It.IsAny<CancellationToken>()))
            .Returns<UpsertRoadSegmentCommand, CancellationToken>((c, ct) => new UpsertRoadSegmentHandler(uow).Handle(c, ct));
        sender.Setup(s => s.Send(It.IsAny<SaveRoadSegmentsCommand>(), It.IsAny<CancellationToken>()))
            .Returns<SaveRoadSegmentsCommand, CancellationToken>((c, ct) => new SaveRoadSegmentsHandler(uow).Handle(c, ct));
        sender.Setup(s => s.Send(It.IsAny<GetRoadSegmentRevisionsQuery>(), It.IsAny<CancellationToken>()))
            .Returns<GetRoadSegmentRevisionsQuery, CancellationToken>((q, ct) => new GetRoadSegmentRevisionsHandler(uow).Handle(q, ct));
        return sender.Object;
    }

    private static RutaTramoController CreateController(ApplicationDbContext context, string email = "jefe@test.bo")
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Email, email) }, "test"));
        return new RutaTramoController(CreateSender(context))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    private static RoadSegmentUpsertDto Upsert(int version, string label = "A → B", int orden = 1, double offset = 0) => new()
    {
        Label = label,
        Orden = orden,
        Version = version,
        Coordenadas = new List<double[]> { new[] { -18.1 + offset, -63.8 }, new[] { -18.2, -63.9 } }
    };

    private static async Task SeedSegmentAsync(ApplicationDbContext context, string zonaId, int orden)
    {
        RoadSegment.TryCreateGeometryFromJson(Line2, out var line);
        context.RoadSegments.Add(new RoadSegment
        {
            ZonaId = zonaId, Label = zonaId, Orden = orden, Geom = line!, Version = 1, CreatedAt = DateTime.UtcNow
        });
        context.RoadSegmentRevisions.Add(new RoadSegmentRevision
        {
            ZonaId = zonaId, Version = 1, Label = zonaId, Orden = orden, Geom = line!, CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    // ── Authorization surface ──────────────────────────────

    [Theory]
    [InlineData(nameof(RutaTramoController.UpsertSegment))]
    [InlineData(nameof(RutaTramoController.UpdateTramos))]
    [InlineData(nameof(RutaTramoController.GetRevisions))]
    public void WriteAndHistoryEndpoints_RequireRoadAdminPolicy(string action)
    {
        var method = typeof(RutaTramoController).GetMethod(action)!;

        method.GetCustomAttributes<AllowAnonymousAttribute>().Should().BeEmpty();
        method.GetCustomAttributes<AuthorizeAttribute>().Should().ContainSingle(a => a.Policy == "RoadAdmin");
    }

    // ── GET ─────────────────────────────────────────────────

    [Fact]
    public async Task GetTramos_ReturnsSegmentsOrderedByOrden_InLegacyShape()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "b", 2);
        await SeedSegmentAsync(context, "a", 1);

        var result = await CreateController(context).GetTramos();

        var list = result.Should().BeOfType<OkObjectResult>().Subject.Value
            .Should().BeAssignableTo<IEnumerable<RoadSegmentReadDto>>().Subject.ToList();
        list.Select(s => s.ZonaId).Should().Equal("a", "b");
        list[0].Id.Should().Be("a");
        list[0].CoordenadasJson.Should().Be(Line2);
        list[0].Version.Should().Be(1);
    }

    // ── PUT {zonaId} ────────────────────────────────────────

    [Fact]
    public async Task UpsertSegment_CreatesSegmentAndFirstRevision()
    {
        using var context = CreateContext();

        var result = await CreateController(context).UpsertSegment("nuevo", Upsert(version: 0));

        var dto = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<RoadSegmentReadDto>().Subject;
        dto.Version.Should().Be(1);
        dto.UpdatedBy.Should().Be("jefe@test.bo");
        var revision = context.RoadSegmentRevisions.Should().ContainSingle().Subject;
        revision.ZonaId.Should().Be("nuevo");
        revision.Version.Should().Be(1);
        revision.CreatedBy.Should().Be("jefe@test.bo");
    }

    [Fact]
    public async Task UpsertSegment_UpdatesWithMatchingVersion_AndAppendsRevision()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);

        var result = await CreateController(context).UpsertSegment("a", Upsert(version: 1, label: "Nuevo", offset: 0.05));

        result.Should().BeOfType<OkObjectResult>();
        var segment = await context.RoadSegments.SingleAsync();
        segment.Version.Should().Be(2);
        segment.Label.Should().Be("Nuevo");
        segment.Geom.Coordinates[0].Y.Should().Be(-18.05);
        context.RoadSegmentRevisions.Select(r => r.Version).Should().BeEquivalentTo(new[] { 1, 2 });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task UpsertSegment_VersionMismatch_Returns409_AndChangesNothing(int staleVersion)
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);

        var result = await CreateController(context).UpsertSegment("a", Upsert(version: staleVersion, offset: 0.05));

        result.Should().BeOfType<ConflictObjectResult>();
        (await context.RoadSegments.SingleAsync()).Version.Should().Be(1);
        context.RoadSegmentRevisions.Should().ContainSingle();
    }

    [Fact]
    public async Task UpsertSegment_CreateWithNonZeroVersion_Returns409()
    {
        using var context = CreateContext();

        var result = await CreateController(context).UpsertSegment("nuevo", Upsert(version: 3));

        result.Should().BeOfType<ConflictObjectResult>();
        context.RoadSegments.Should().BeEmpty();
    }

    [Fact]
    public async Task UpsertSegment_InvalidGeometry_Returns400_AndChangesNothing()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);
        var dto = Upsert(version: 1);
        dto.Coordenadas = new List<double[]> { new[] { -18.1, -63.8 } };

        var result = await CreateController(context).UpsertSegment("a", dto);

        result.Should().BeOfType<BadRequestObjectResult>();
        (await context.RoadSegments.SingleAsync()).Version.Should().Be(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Con Espacios")]
    [InlineData("a/b")]
    public async Task UpsertSegment_InvalidZonaId_Returns400(string zonaId)
    {
        using var context = CreateContext();

        var result = await CreateController(context).UpsertSegment(zonaId, Upsert(version: 0));

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpsertSegment_EmptyLabel_Returns400()
    {
        using var context = CreateContext();

        var result = await CreateController(context).UpsertSegment("a", Upsert(version: 0, label: " "));

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // ── GET {zonaId}/revisions ──────────────────────────────

    [Fact]
    public async Task GetRevisions_ListsVersionsNewestFirst()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);
        await CreateController(context).UpsertSegment("a", Upsert(version: 1, offset: 0.05));

        var result = await CreateController(context).GetRevisions("a");

        var list = result.Should().BeOfType<OkObjectResult>().Subject.Value
            .Should().BeAssignableTo<IEnumerable<RoadSegmentRevisionDto>>().Subject.ToList();
        list.Select(r => r.Version).Should().Equal(2, 1);
        list[0].PointCount.Should().Be(2);
    }

    [Fact]
    public async Task GetRevisions_UnknownSegment_Returns404()
    {
        using var context = CreateContext();

        (await CreateController(context).GetRevisions("nope")).Should().BeOfType<NotFoundResult>();
    }

    // ── Legacy bulk PUT ─────────────────────────────────────

    [Fact]
    public async Task UpdateTramos_NeverRemovesSegmentsAbsentFromThePayload()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);
        await SeedSegmentAsync(context, "b", 2);

        var result = await CreateController(context).UpdateTramos(new List<RutaTramoUpdateDto>
        {
            new() { ZonaId = "a", Label = "A editado", CoordenadasJson = "[[-18.15, -63.8], [-18.2, -63.9]]" }
        });

        result.Should().BeOfType<OkObjectResult>();
        var segments = await context.RoadSegments.OrderBy(s => s.ZonaId).ToListAsync();
        segments.Select(s => s.ZonaId).Should().Equal("a", "b");
        segments[0].Version.Should().Be(2);
        segments[0].Label.Should().Be("A editado");
        segments[1].Version.Should().Be(1);
        segments[1].Geom.NumPoints.Should().Be(2);
    }

    [Fact]
    public async Task UpdateTramos_UnchangedSegment_KeepsVersionAndWritesNoRevision()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);

        await CreateController(context).UpdateTramos(new List<RutaTramoUpdateDto>
        {
            new() { ZonaId = "a", Label = "a", CoordenadasJson = Line2 }
        });

        (await context.RoadSegments.SingleAsync()).Version.Should().Be(1);
        context.RoadSegmentRevisions.Should().ContainSingle();
    }

    [Fact]
    public async Task UpdateTramos_AnyInvalidItem_Returns400_AndWritesNothing()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);

        var result = await CreateController(context).UpdateTramos(new List<RutaTramoUpdateDto>
        {
            new() { ZonaId = "a", Label = "A editado", CoordenadasJson = "[[-18.15, -63.8], [-18.2, -63.9]]" },
            new() { ZonaId = "b", Label = "B", CoordenadasJson = "[]" }
        });

        result.Should().BeOfType<BadRequestObjectResult>();
        (await context.RoadSegments.SingleAsync()).Version.Should().Be(1);
        context.RoadSegmentRevisions.Should().ContainSingle();
    }

    [Fact]
    public async Task UpdateTramos_DuplicateZonaIds_Returns400()
    {
        using var context = CreateContext();

        var result = await CreateController(context).UpdateTramos(new List<RutaTramoUpdateDto>
        {
            new() { ZonaId = "a", Label = "A", CoordenadasJson = Line2 },
            new() { ZonaId = "a", Label = "A2", CoordenadasJson = Line2 }
        });

        result.Should().BeOfType<BadRequestObjectResult>();
        context.RoadSegments.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateTramos_CreatesNewSegmentsWithOrdenFromPosition()
    {
        using var context = CreateContext();
        await SeedSegmentAsync(context, "a", 1);

        await CreateController(context).UpdateTramos(new List<RutaTramoUpdateDto>
        {
            new() { ZonaId = "z", Label = "Z", CoordenadasJson = Line2 },
            new() { ZonaId = "a", Label = "a", CoordenadasJson = Line2 }
        });

        var z = await context.RoadSegments.SingleAsync(s => s.ZonaId == "z");
        z.Orden.Should().Be(1);
        z.Version.Should().Be(1);
        (await context.RoadSegments.SingleAsync(s => s.ZonaId == "a")).Orden.Should().Be(2);
        context.RoadSegmentRevisions.Count().Should().Be(3);
    }
}
