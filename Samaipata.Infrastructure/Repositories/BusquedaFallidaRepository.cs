using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IBusquedaFallidaRepository"/>.</summary>
public class BusquedaFallidaRepository : Repository<BusquedaFallida>, IBusquedaFallidaRepository
{
    public BusquedaFallidaRepository(ApplicationDbContext context) : base(context) { }

    /// <inheritdoc />
    public async Task<(List<BusquedaFallida> Items, int TotalCount)> GetPagedAsync(
        bool? atendidas, string? search, int page, int pageSize)
    {
        var query = _dbSet.AsNoTracking();

        if (atendidas.HasValue)
        {
            query = query.Where(b => b.Atendida == atendidas.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(b => b.Termino.ToLower().Contains(searchLower));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(b => b.Conteo)
            .ThenByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    /// <inheritdoc />
    public async Task<List<BusquedaFallidaTotal>> GetTopPendingAsync(int cantidad)
    {
        var rows = await _dbSet
            .AsNoTracking()
            .Where(b => !b.Atendida)
            .GroupBy(b => b.Termino)
            .Select(g => new
            {
                Termino = g.Key,
                ConteoTotal = g.Sum(b => b.Conteo),
                PrimeraBusqueda = g.Min(b => b.CreatedAt),
                UltimaBusqueda = g.Max(b => b.CreatedAt)
            })
            .OrderByDescending(x => x.ConteoTotal)
            .Take(cantidad)
            .ToListAsync();

        return rows.Select(r => new BusquedaFallidaTotal(r.Termino, r.ConteoTotal, r.PrimeraBusqueda, r.UltimaBusqueda)).ToList();
    }
}
