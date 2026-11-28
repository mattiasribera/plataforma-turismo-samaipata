using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class EtiquetaRepository : Repository<Etiqueta>, IEtiquetaRepository
{
    public EtiquetaRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Etiqueta?> GetByNombreAsync(string nombre)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Nombre == nombre);
    }

    public async Task<List<EtiquetaWithCount>> GetAllWithAtractivosCountAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Select(e => new EtiquetaWithCount(e, e.AtractivoEtiquetas != null ? e.AtractivoEtiquetas.Count : 0))
            .ToListAsync();
    }
}
