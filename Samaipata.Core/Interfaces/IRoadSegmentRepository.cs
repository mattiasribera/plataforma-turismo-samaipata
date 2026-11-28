using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>
/// Persistence port for the RN7 road geometry (<see cref="RoadSegment"/>) and its append-only
/// <see cref="RoadSegmentRevision"/> history. Segments are keyed by their string <c>ZonaId</c>, so this port
/// does not extend <see cref="IRepository{T}"/> (whose key is a Guid). Geometry is stored and returned as-is.
/// </summary>
public interface IRoadSegmentRepository
{
    /// <summary>Returns every segment (not tracked), ordered by <c>Orden</c> then <c>ZonaId</c>.</summary>
    Task<List<RoadSegment>> GetOrderedAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the tracked segment with <paramref name="zonaId"/>, or null.</summary>
    Task<RoadSegment?> GetByZonaIdAsync(string zonaId, CancellationToken cancellationToken = default);

    /// <summary>Returns the tracked segments whose <c>ZonaId</c> is in <paramref name="zonaIds"/>, keyed by it.</summary>
    Task<Dictionary<string, RoadSegment>> GetByZonaIdsAsync(IReadOnlyCollection<string> zonaIds, CancellationToken cancellationToken = default);

    /// <summary>Returns the revisions of one segment (not tracked), newest version first.</summary>
    Task<List<RoadSegmentRevision>> GetRevisionsAsync(string zonaId, CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new segment; written by the next save.</summary>
    void Add(RoadSegment segment);

    /// <summary>Starts tracking a new revision; written by the next save.</summary>
    void AddRevision(RoadSegmentRevision revision);

    /// <summary>
    /// Saves all pending changes of the unit of work. Returns <c>false</c> when a concurrent writer won
    /// (optimistic concurrency failure or unique key violation); any other failure is rethrown.
    /// </summary>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default);
}
