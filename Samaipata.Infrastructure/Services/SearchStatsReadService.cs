using Microsoft.EntityFrameworkCore;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Services;

/// <summary>EF Core queries of the admin search analytics. Ties are broken by term so the order is stable.</summary>
public class SearchStatsReadService : ISearchStatsReadService
{
    private readonly ApplicationDbContext _context;

    public SearchStatsReadService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<BusquedaTerminoDto>> GetTopBusquedasAsync(int limit)
    {
        var rows = await _context.BusquedasRegistradas
            .AsNoTracking()
            .GroupBy(b => b.Termino)
            .Select(g => new { Termino = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Termino)
            .Take(limit)
            .ToListAsync();

        return rows.Select(r => new BusquedaTerminoDto { Termino = r.Termino, TotalBusquedas = r.Total }).ToList();
    }

    public async Task<List<BusquedaTerminoDto>> GetTopSinResultadosAsync(int limit)
    {
        var rows = await _context.BusquedasFallidas
            .AsNoTracking()
            .GroupBy(b => b.Termino)
            .Select(g => new { Termino = g.Key, Total = g.Sum(b => b.Conteo) })
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Termino)
            .Take(limit)
            .ToListAsync();

        return rows.Select(r => new BusquedaTerminoDto { Termino = r.Termino, TotalBusquedas = r.Total }).ToList();
    }
}
