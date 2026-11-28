using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class PuntoReferenciaRepository : IPuntoReferenciaRepository
{
    private readonly ApplicationDbContext _context;

    public PuntoReferenciaRepository(ApplicationDbContext context) => _context = context;

    public async Task<List<PuntoReferenciaAbc>> GetAllAsync()
    {
        return await _context.PuntosReferenciaAbc
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .ToListAsync();
    }
}
