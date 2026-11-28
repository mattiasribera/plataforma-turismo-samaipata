using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>Read port for the admin search analytics (GET /api/buscar/stats).</summary>
public interface ISearchStatsReadService
{
    /// <summary>The <paramref name="limit"/> most searched terms that returned results, by number of searches.</summary>
    Task<List<BusquedaTerminoDto>> GetTopBusquedasAsync(int limit);

    /// <summary>
    /// The <paramref name="limit"/> most searched terms without results, by summed failed-search count (attended
    /// ones included: the table keeps the history).
    /// </summary>
    Task<List<BusquedaTerminoDto>> GetTopSinResultadosAsync(int limit);
}
