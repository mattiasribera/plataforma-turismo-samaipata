using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class AtractivoRepository : Repository<Atractivo>, IAtractivoRepository
{
    public AtractivoRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Atractivo?> GetBySlugAsync(string slug)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Include(a => a.Imagenes)
            .FirstOrDefaultAsync(a => a.Slug == slug);
    }

    public async Task<Atractivo?> GetByIdWithIncludesAsync(Guid id)
    {
        return await _dbSet
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Include(a => a.Imagenes)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<Atractivo>> GetAllWithIncludesAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Include(a => a.Imagenes)
            .ToListAsync();
    }

    public async Task<IEnumerable<Atractivo>> SearchAsync(string query, Guid? categoriaId = null, Guid? ubicacionId = null)
    {
        var queryable = _dbSet
            .AsNoTracking()
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Include(a => a.Imagenes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.ToLower();
            queryable = queryable.Where(a => 
                (a.Nombre != null && a.Nombre.ToLower().Contains(q)) || 
                (a.Descripcion != null && a.Descripcion.ToLower().Contains(q)));
        }

        if (categoriaId.HasValue)
        {
            queryable = queryable.Where(a => a.CategoriaId == categoriaId);
        }

        if (ubicacionId.HasValue)
        {
            queryable = queryable.Where(a => a.UbicacionId == ubicacionId);
        }

        return await queryable.ToListAsync();
    }

    public async Task<(IEnumerable<Atractivo> Items, int TotalCount)> SearchPagedAsync(
        string query, Guid? categoriaId, int page, int pageSize)
    {
        var queryable = _dbSet
            .AsNoTracking()
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Include(a => a.Imagenes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.ToLower();
            queryable = queryable.Where(a => 
                (a.Nombre != null && a.Nombre.ToLower().Contains(q)) || 
                (a.Descripcion != null && a.Descripcion.ToLower().Contains(q)));
        }

        if (categoriaId.HasValue)
        {
            queryable = queryable.Where(a => a.CategoriaId == categoriaId);
        }

        var totalCount = await queryable.CountAsync();
        var items = await queryable
            .OrderBy(a => a.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, totalCount);
    }

    public async Task<IEnumerable<Atractivo>> GetByCategoriaAsync(Guid categoriaId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(a => a.CategoriaId == categoriaId)
            .Include(a => a.Categoria)
            .Include(a => a.Ubicacion)
            .Include(a => a.Imagenes)
            .ToListAsync();
    }

    public async Task<IEnumerable<Atractivo>> GetByUbicacionAsync(Guid ubicacionId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(a => a.UbicacionId == ubicacionId)
            .Include(a => a.Imagenes)
            .ToListAsync();
    }

    public async Task<int> CountByCategoriaAsync(Guid categoriaId)
    {
        return await _dbSet.AsNoTracking().CountAsync(a => a.CategoriaId == categoriaId);
    }

    public async Task AddImageAsync(Guid atractivoId, AtractivoImagen imagen, CancellationToken ct = default)
    {
        var atractivo = await _dbSet
            .Include(a => a.Imagenes)
            .FirstOrDefaultAsync(a => a.Id == atractivoId, ct);
        if (atractivo == null) return;

        if (imagen.EsPrincipal)
            foreach (var img in atractivo.Imagenes)
                img.EsPrincipal = false;

        atractivo.Imagenes.Add(imagen);
    }
}
