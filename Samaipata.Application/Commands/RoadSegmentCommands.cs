using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Lists every RN7 segment ordered by <c>Orden</c> then <c>ZonaId</c>, in the legacy RutaTramo shape.</summary>
public record GetRoadSegmentsQuery : IRequest<List<RoadSegmentReadDto>>;

/// <summary>
/// Creates or updates one segment. <see cref="Version"/> must equal the current version (0 to create).
/// <see cref="Coordenadas"/> are <c>[lat, lng]</c> pairs copied as-is into the geometry.
/// </summary>
public record UpsertRoadSegmentCommand(
    string ZonaId, string? Label, int Orden, IReadOnlyList<double[]?>? Coordenadas, int Version, string? User)
    : IRequest<RoadSegmentWriteResult<RoadSegmentReadDto>>;

/// <summary>One item of the legacy bulk save (order = position in the list).</summary>
public record RoadSegmentBulkItem(string ZonaId, string Label, string CoordenadasJson);

/// <summary>
/// Legacy bulk save: upserts every listed segment in one save and never deletes. A null item is reported as
/// empty. Unchanged segments keep their version and get no revision. Returns the full ordered list.
/// </summary>
public record SaveRoadSegmentsCommand(IReadOnlyList<RoadSegmentBulkItem?> Items, string? User)
    : IRequest<RoadSegmentWriteResult<List<RoadSegmentReadDto>>>;

/// <summary>Lists the revisions of one segment, newest first. Returns null when the segment has none.</summary>
public record GetRoadSegmentRevisionsQuery(string ZonaId) : IRequest<List<RoadSegmentRevisionDto>?>;

/// <summary>Outcome of a road segment write.</summary>
public enum RoadSegmentWriteOutcome
{
    /// <summary>Changes were saved; <see cref="RoadSegmentWriteResult{T}.Value"/> holds the response.</summary>
    Saved,

    /// <summary>The input was rejected; <see cref="RoadSegmentWriteResult{T}.Error"/> holds the message.</summary>
    Invalid,

    /// <summary>The supplied version is stale; <see cref="RoadSegmentWriteResult{T}.CurrentVersion"/> holds the current one.</summary>
    VersionConflict,

    /// <summary>A concurrent writer won while saving; nothing was written.</summary>
    SaveConflict,
}

/// <summary>Result of a road segment write, mapped to HTTP by the controller.</summary>
public sealed record RoadSegmentWriteResult<T>(
    RoadSegmentWriteOutcome Outcome, T? Value = default, string? Error = null, int CurrentVersion = 0)
{
    public static RoadSegmentWriteResult<T> Saved(T value) => new(RoadSegmentWriteOutcome.Saved, value);

    public static RoadSegmentWriteResult<T> Invalid(string error) => new(RoadSegmentWriteOutcome.Invalid, Error: error);

    public static RoadSegmentWriteResult<T> VersionConflict(int currentVersion) =>
        new(RoadSegmentWriteOutcome.VersionConflict, CurrentVersion: currentVersion);

    public static RoadSegmentWriteResult<T> SaveConflict() => new(RoadSegmentWriteOutcome.SaveConflict);
}
