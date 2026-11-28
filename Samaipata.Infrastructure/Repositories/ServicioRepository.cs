using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure.Services;

namespace Samaipata.Infrastructure.Repositories;

public class ServicioRepository : Repository<Servicio>, IServicioRepository
{
    public ServicioRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Servicio?> GetBySlugAsync(string slug)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .FirstOrDefaultAsync(s => s.Slug == slug);
    }

    public async Task<Servicio?> GetByIdWithIncludesAsync(Guid id)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<IEnumerable<Servicio>> GetAllWithIncludesAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .ToListAsync();
    }

    public async Task<IEnumerable<Servicio>> SearchAsync(string query, Guid? categoriaId = null)
    {
        var queryable = _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.ToLower();
            queryable = queryable.Where(s => 
                (s.Nombre != null && s.Nombre.ToLower().Contains(q)) || 
                (s.Descripcion != null && s.Descripcion.ToLower().Contains(q)));
        }

        if (categoriaId.HasValue)
        {
            queryable = queryable.Where(s => s.CategoriaId == categoriaId);
        }

        return await queryable.ToListAsync();
    }

    public async Task<IEnumerable<Servicio>> GetByCategoriaAsync(Guid categoriaId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(s => s.CategoriaId == categoriaId)
            .Include(s => s.Imagenes)
            .ToListAsync();
    }

    // Query shapes below were moved verbatim from the former API ServicioService.

    public async Task<(List<Servicio> Items, int TotalCount)> GetActivePagedAsync(ServicioListCriteria criteria)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .Where(s => (criteria.IncludeInactive || s.EsActivo) && s.DeletedAt == null);

        if (criteria.Destacados.HasValue)
            query = query.Where(s => s.EsDestacado == criteria.Destacados.Value);

        if (!string.IsNullOrEmpty(criteria.Categoria))
            query = query.Where(s => s.Categoria != null && s.Categoria.Slug == criteria.Categoria);

        if (!string.IsNullOrEmpty(criteria.Subcategoria))
            query = query.Where(s => s.Subcategoria == criteria.Subcategoria);

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            // % and _ in the term are escaped, so they match literally.
            var searchTerm = LikePattern.Contains(criteria.Search);
            query = query.Where(s =>
                (s.Nombre != null && EF.Functions.ILike(s.Nombre, searchTerm, LikePattern.EscapeCharacter)) ||
                (s.Descripcion != null && EF.Functions.ILike(s.Descripcion, searchTerm, LikePattern.EscapeCharacter)));
        }

        var totalCount = await query.CountAsync();

        // Destacados always come first, then the chosen sort.
        var destacadosFirst = query.OrderByDescending(s => s.EsDestacado);
        query = criteria.SortBy.ToLower() switch
        {
            "nombre" => criteria.IsDescending ? destacadosFirst.ThenByDescending(s => s.Nombre) : destacadosFirst.ThenBy(s => s.Nombre),
            "precio" => criteria.IsDescending ? destacadosFirst.ThenByDescending(s => s.PrecioDesde) : destacadosFirst.ThenBy(s => s.PrecioDesde),
            _ => destacadosFirst.ThenBy(s => s.Nombre)
        };

        var servicios = await query
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return (servicios, totalCount);
    }

    public Task<Servicio?> GetActiveBySlugWithDetailsAsync(string slug)
    {
        return _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .FirstOrDefaultAsync(s => s.Slug.ToLower() == slug.ToLower() && s.EsActivo && s.DeletedAt == null);
    }

    public Task<Servicio?> GetActiveByIdWithDetailsAsync(Guid id, bool includeInactive = false)
    {
        return _dbSet
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .FirstOrDefaultAsync(s => s.Id == id && (includeInactive || s.EsActivo) && s.DeletedAt == null);
    }

    public Task<Servicio?> GetWithImagenesForUpdateAsync(Guid id)
    {
        return _dbSet
            .Include(s => s.Imagenes)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public Task<List<Servicio>> GetSoftDeletedWithDetailsAsync()
    {
        return _dbSet
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .Where(s => s.IsDeleted)
            .ToListAsync();
    }

    public Task<Servicio?> GetSoftDeletedForUpdateAsync(Guid id)
    {
        return _dbSet
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == id && s.IsDeleted);
    }

    public Task<List<Servicio>> GetRelatedCandidatesAsync(Guid excludedId, Guid? categoriaId)
    {
        return _dbSet
            .AsNoTracking()
            .Include(s => s.Categoria)
            .Include(s => s.Ubicacion)
            .Include(s => s.Imagenes)
            .Where(s => s.Id != excludedId && !s.IsDeleted && s.DeletedAt == null && s.EsActivo
                && s.CategoriaId == categoriaId)
            .ToListAsync();
    }

    public Task<List<ServicioImagen>> GetImagenesForUpdateAsync(Guid servicioId)
    {
        return _context.ServicioImagenes.Where(i => i.ServicioId == servicioId).ToListAsync();
    }

    public Task<List<ServicioImagen>> GetImagenesForUpdateAsync(Guid servicioId, IReadOnlyCollection<Guid> imageIds)
    {
        return _context.ServicioImagenes
            .Where(i => i.ServicioId == servicioId && imageIds.Contains(i.Id))
            .ToListAsync();
    }

    public Task<List<ServicioImagen>> GetImagenesDeletedSinceForUpdateAsync(Guid servicioId, DateTime deletedSince)
    {
        return _context.ServicioImagenes
            .IgnoreQueryFilters()
            .Where(i => i.ServicioId == servicioId && i.IsDeleted && i.DeletedAt >= deletedSince)
            .ToListAsync();
    }

    public void RemoveImagenes(IEnumerable<ServicioImagen> imagenes)
    {
        _context.ServicioImagenes.RemoveRange(imagenes);
    }

    public void AddImagen(ServicioImagen imagen)
    {
        _context.ServicioImagenes.Add(imagen);
    }
}
