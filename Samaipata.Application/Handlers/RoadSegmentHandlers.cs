using System.Text.RegularExpressions;
using MediatR;
using NetTopologySuite.Geometries;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping, input rules and the versioned write of the RN7 road vertical.</summary>
public static partial class RoadSegmentMapping
{
    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}$")]
    private static partial Regex ZonaIdPattern();

    public static RoadSegmentReadDto ToDto(RoadSegment s) => new()
    {
        Id = s.ZonaId,
        ZonaId = s.ZonaId,
        Label = s.Label,
        Orden = s.Orden,
        CoordenadasJson = RoadSegment.ToLatLngJson(s.Geom),
        Version = s.Version,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt,
        UpdatedBy = s.UpdatedBy
    };

    public static RoadSegmentRevisionDto ToRevisionDto(RoadSegmentRevision r) => new()
    {
        Version = r.Version,
        Label = r.Label,
        Orden = r.Orden,
        PointCount = r.Geom.NumPoints,
        CreatedAt = r.CreatedAt,
        CreatedBy = r.CreatedBy
    };

    public static string? ValidateZonaId(string? zonaId) =>
        zonaId != null && ZonaIdPattern().IsMatch(zonaId)
            ? null
            : "zonaId must be 1-64 lowercase letters, digits or dashes.";

    public static string? ValidateLabel(string? label) =>
        string.IsNullOrWhiteSpace(label) || label.Trim().Length > RoadSegment.LabelMaxLength
            ? $"label is required (max {RoadSegment.LabelMaxLength} characters)."
            : null;

    /// <summary>Creates or updates the tracked segment, bumps its version and appends the revision.</summary>
    public static RoadSegment ApplyChange(
        IRoadSegmentRepository repository, RoadSegment? segment, string zonaId, string label, int orden,
        LineString geometry, string? user)
    {
        var now = DateTime.UtcNow;
        if (segment == null)
        {
            segment = new RoadSegment { ZonaId = zonaId, Version = 0, CreatedAt = now };
            repository.Add(segment);
        }
        else
        {
            segment.UpdatedAt = now;
        }

        segment.Label = label;
        segment.Orden = orden;
        segment.Geom = geometry;
        segment.Version += 1;
        segment.UpdatedBy = user;

        repository.AddRevision(new RoadSegmentRevision
        {
            ZonaId = zonaId,
            Version = segment.Version,
            Geom = geometry.Copy() as LineString ?? geometry,
            Label = label,
            Orden = orden,
            CreatedAt = now,
            CreatedBy = user
        });

        return segment;
    }
}

public class GetRoadSegmentsHandler : IRequestHandler<GetRoadSegmentsQuery, List<RoadSegmentReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetRoadSegmentsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<RoadSegmentReadDto>> Handle(GetRoadSegmentsQuery request, CancellationToken ct)
    {
        var segments = await _uow.RoadSegments.GetOrderedAsync(ct);
        return segments.Select(RoadSegmentMapping.ToDto).ToList();
    }
}

public class UpsertRoadSegmentHandler
    : IRequestHandler<UpsertRoadSegmentCommand, RoadSegmentWriteResult<RoadSegmentReadDto>>
{
    private readonly IUnitOfWork _uow;

    public UpsertRoadSegmentHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<RoadSegmentWriteResult<RoadSegmentReadDto>> Handle(UpsertRoadSegmentCommand request, CancellationToken ct)
    {
        LineString? geometry = null;
        var error = RoadSegmentMapping.ValidateZonaId(request.ZonaId) ?? RoadSegmentMapping.ValidateLabel(request.Label)
            ?? RoadSegment.TryCreateGeometry(request.Coordenadas?.Select(p => (IReadOnlyList<double>)p!).ToList(), out geometry);
        if (error != null)
            return RoadSegmentWriteResult<RoadSegmentReadDto>.Invalid(error);

        var repository = _uow.RoadSegments;
        var segment = await repository.GetByZonaIdAsync(request.ZonaId, ct);
        var currentVersion = segment?.Version ?? 0;
        if (request.Version != currentVersion)
            return RoadSegmentWriteResult<RoadSegmentReadDto>.VersionConflict(currentVersion);

        segment = RoadSegmentMapping.ApplyChange(
            repository, segment, request.ZonaId, request.Label!.Trim(), request.Orden, geometry!, request.User);

        if (!await repository.TrySaveChangesAsync(ct))
            return RoadSegmentWriteResult<RoadSegmentReadDto>.SaveConflict();

        return RoadSegmentWriteResult<RoadSegmentReadDto>.Saved(RoadSegmentMapping.ToDto(segment));
    }
}

public class SaveRoadSegmentsHandler
    : IRequestHandler<SaveRoadSegmentsCommand, RoadSegmentWriteResult<List<RoadSegmentReadDto>>>
{
    private readonly IUnitOfWork _uow;

    public SaveRoadSegmentsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<RoadSegmentWriteResult<List<RoadSegmentReadDto>>> Handle(SaveRoadSegmentsCommand request, CancellationToken ct)
    {
        var items = request.Items;
        if (items == null || items.Count == 0)
            return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.Invalid("Se requiere al menos un tramo");

        if (items.Select(t => t?.ZonaId).Distinct().Count() != items.Count)
            return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.Invalid("Duplicate zonaId in payload.");

        var parsed = new List<(string ZonaId, string Label, LineString Geometry)>();
        for (var i = 0; i < items.Count; i++)
        {
            var t = items[i];
            if (t == null)
                return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.Invalid($"Item {i} is empty.");
            LineString? geometry = null;
            var error = RoadSegmentMapping.ValidateZonaId(t.ZonaId) ?? RoadSegmentMapping.ValidateLabel(t.Label)
                ?? RoadSegment.TryCreateGeometryFromJson(t.CoordenadasJson, out geometry);
            if (error != null)
                return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.Invalid($"Item {i} ({t.ZonaId}): {error}");
            parsed.Add((t.ZonaId, t.Label.Trim(), geometry!));
        }

        var repository = _uow.RoadSegments;
        var existing = await repository.GetByZonaIdsAsync(parsed.Select(p => p.ZonaId).ToList(), ct);

        for (var i = 0; i < parsed.Count; i++)
        {
            var (zonaId, label, geometry) = parsed[i];
            var orden = i + 1;
            existing.TryGetValue(zonaId, out var segment);
            if (segment != null && segment.Label == label && segment.Orden == orden && segment.Geom.EqualsExact(geometry))
                continue;

            RoadSegmentMapping.ApplyChange(repository, segment, zonaId, label, orden, geometry, request.User);
        }

        if (!await repository.TrySaveChangesAsync(ct))
            return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.SaveConflict();

        var segments = await repository.GetOrderedAsync(ct);
        return RoadSegmentWriteResult<List<RoadSegmentReadDto>>.Saved(segments.Select(RoadSegmentMapping.ToDto).ToList());
    }
}

public class GetRoadSegmentRevisionsHandler : IRequestHandler<GetRoadSegmentRevisionsQuery, List<RoadSegmentRevisionDto>?>
{
    private readonly IUnitOfWork _uow;

    public GetRoadSegmentRevisionsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<RoadSegmentRevisionDto>?> Handle(GetRoadSegmentRevisionsQuery request, CancellationToken ct)
    {
        var revisions = await _uow.RoadSegments.GetRevisionsAsync(request.ZonaId, ct);
        return revisions.Count == 0 ? null : revisions.Select(RoadSegmentMapping.ToRevisionDto).ToList();
    }
}
