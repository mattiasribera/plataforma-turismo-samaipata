using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class UbicacionRepository : Repository<Ubicacion>, IUbicacionRepository
{
    public UbicacionRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Ubicacion?> GetByNombreAsync(string nombre)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(u => u.Nombre == nombre);
    }

    public async Task<List<UbicacionWithCount>> GetAllWithCountsAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Select(u => new UbicacionWithCount(
                u,
                u.Atractivos != null ? u.Atractivos.Count : 0,
                u.Servicios != null ? u.Servicios.Count : 0))
            .ToListAsync();
    }
}
