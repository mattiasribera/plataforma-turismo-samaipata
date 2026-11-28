using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class NoticiaRepository : Repository<Noticia>, INoticiaRepository
{
    public NoticiaRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Noticia?> GetBySlugAsync(string slug)
    {
        return await _dbSet.FirstOrDefaultAsync(n => n.Slug == slug);
    }

    public async Task<bool> AnyBySlugAsync(string slug)
    {
        return await _dbSet.AnyAsync(n => n.Slug == slug);
    }

    public async Task<(List<Noticia> Items, int TotalCount)> GetPagedAsync(EstadoNoticia? estado, int page, int pageSize)
    {
        var query = _dbSet.AsNoTracking();
        if (estado.HasValue)
            query = query.Where(n => n.Estado == estado.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }

    public async Task<(List<Noticia> Items, int TotalCount)> GetPublicasPagedAsync(int page, int pageSize)
    {
        var query = _dbSet.Where(n => n.Estado == EstadoNoticia.Publicado).AsNoTracking();
        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
}
