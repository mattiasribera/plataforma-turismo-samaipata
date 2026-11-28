using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>
/// Read port for the public search. The implementation owns the provider-specific matching
/// (case-insensitive LIKE on name or description, active and not deleted rows only).
/// </summary>
public interface ISearchReadService
{
    /// <summary>Active, not deleted atractivos whose name or description contains <paramref name="query"/>.</summary>
    Task<List<SearchHit>> FindAtractivosAsync(string query);

    /// <summary>Active, not deleted servicios whose name or description contains <paramref name="query"/>.</summary>
    Task<List<SearchHit>> FindServiciosAsync(string query);
}
