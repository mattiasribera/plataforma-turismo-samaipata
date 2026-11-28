using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class IncidenteRepository : IIncidenteRepository
{
    private readonly ApplicationDbContext _context;

    public IncidenteRepository(ApplicationDbContext context) => _context = context;

    public async Task<List<IncidenteCarretera>> GetAllAsync()
    {
        return await _context.IncidentesCarretera
            .AsNoTracking()
            .OrderByDescending(i => i.FechaActualizacion)
            .ToListAsync();
    }

    public async Task<List<IncidenteCarretera>> GetFilteredAsync(int? nivelMin, string? ruta)
    {
        var query = _context.IncidentesCarretera.AsNoTracking();

        if (nivelMin.HasValue)
            query = query.Where(i => i.NivelAlerta >= nivelMin.Value);

        if (!string.IsNullOrWhiteSpace(ruta))
            query = query.Where(i => i.Ruta == ruta);

        return await query
            .OrderByDescending(i => i.NivelAlerta)
            .ThenByDescending(i => i.FechaActualizacion)
            .ToListAsync();
    }

    public async Task<IncidenteCarretera?> GetByIdAsync(int id)
    {
        return await _context.IncidentesCarretera.FindAsync(id);
    }

    public void Add(IncidenteCarretera incidente)
    {
        _context.IncidentesCarretera.Add(incidente);
    }

    public void Remove(IncidenteCarretera incidente)
    {
        _context.IncidentesCarretera.Remove(incidente);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
