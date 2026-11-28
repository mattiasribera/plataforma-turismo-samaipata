using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class CategoriaRepository : Repository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Categoria?> GetByNombreAsync(string nombre)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(c => c.Nombre == nombre);
    }

    public async Task<Categoria?> GetBySlugAsync(string slug)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == slug);
    }

    public async Task<List<CategoriaWithCount>> GetAllWithAtractivosCountAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Select(c => new CategoriaWithCount(c, c.Atractivos != null ? c.Atractivos.Count : 0))
            .ToListAsync();
    }
}
