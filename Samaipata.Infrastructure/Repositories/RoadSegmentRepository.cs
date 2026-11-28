using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core / PostGIS implementation of <see cref="IRoadSegmentRepository"/>.</summary>
public class RoadSegmentRepository : IRoadSegmentRepository
{
    private readonly ApplicationDbContext _context;

    public RoadSegmentRepository(ApplicationDbContext context) => _context = context;

    /// <inheritdoc />
    public Task<List<RoadSegment>> GetOrderedAsync(CancellationToken cancellationToken = default) =>
        _context.RoadSegments
            .AsNoTracking()
            .OrderBy(s => s.Orden)
            .ThenBy(s => s.ZonaId)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<RoadSegment?> GetByZonaIdAsync(string zonaId, CancellationToken cancellationToken = default) =>
        _context.RoadSegments.FirstOrDefaultAsync(s => s.ZonaId == zonaId, cancellationToken);

    /// <inheritdoc />
    public Task<Dictionary<string, RoadSegment>> GetByZonaIdsAsync(
        IReadOnlyCollection<string> zonaIds, CancellationToken cancellationToken = default)
    {
        var ids = zonaIds.ToList();
        return _context.RoadSegments.Where(s => ids.Contains(s.ZonaId)).ToDictionaryAsync(s => s.ZonaId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<RoadSegmentRevision>> GetRevisionsAsync(string zonaId, CancellationToken cancellationToken = default) =>
        _context.RoadSegmentRevisions
            .AsNoTracking()
            .Where(r => r.ZonaId == zonaId)
            .OrderByDescending(r => r.Version)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(RoadSegment segment) => _context.RoadSegments.Add(segment);

    /// <inheritdoc />
    public void AddRevision(RoadSegmentRevision revision) => _context.RoadSegmentRevisions.Add(revision);

    /// <inheritdoc />
    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || IsUniqueViolation(ex))
        {
            return false;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation };
}
