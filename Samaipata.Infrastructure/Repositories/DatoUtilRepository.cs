using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IDatoUtilRepository"/>.</summary>
public class DatoUtilRepository : Repository<DatoUtil>, IDatoUtilRepository
{
    public DatoUtilRepository(ApplicationDbContext context) : base(context) { }

    /// <inheritdoc />
    public async Task<(List<DatoUtil> Items, int TotalCount)> GetActivePagedAsync(
        string? categoria, string? search, string sortBy, bool descending, int page, int pageSize,
        bool includeInactive = false)
    {
        var query = _dbSet.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(d => d.EsActivo);
        }

        if (!string.IsNullOrEmpty(categoria))
        {
            query = query.Where(d => d.Categoria == categoria);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(d => (d.Titulo != null && d.Titulo.ToLower().Contains(term)) ||
                                     (d.Descripcion != null && d.Descripcion.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();

        query = sortBy.ToLower() switch
        {
            "categoria" => descending ? query.OrderByDescending(d => d.Categoria) : query.OrderBy(d => d.Categoria),
            "titulo" => descending ? query.OrderByDescending(d => d.Titulo) : query.OrderBy(d => d.Titulo),
            "orden" => descending ? query.OrderByDescending(d => d.OrdenDisplay) : query.OrderBy(d => d.OrdenDisplay),
            _ => query.OrderBy(d => d.OrdenDisplay).ThenBy(d => d.Titulo)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    /// <inheritdoc />
    public Task<List<string>> GetActiveCategoriasAsync() =>
        _dbSet.AsNoTracking()
            .Where(d => d.EsActivo)
            .Select(d => d.Categoria)
            .Distinct()
            .ToListAsync();

    /// <inheritdoc />
    public Task<List<DatoUtil>> GetActiveEmergencyContactsAsync() =>
        _dbSet.AsNoTracking()
            .Where(d => d.EsActivo && d.EsEmergencia)
            .OrderBy(d => d.OrdenDisplay)
            .ThenBy(d => d.Titulo)
            .ToListAsync();
}
