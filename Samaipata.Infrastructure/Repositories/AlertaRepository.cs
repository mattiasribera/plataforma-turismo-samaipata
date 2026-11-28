using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class AlertaRepository : IAlertaRepository
{
    private readonly ApplicationDbContext _context;

    public AlertaRepository(ApplicationDbContext context) => _context = context;

    public async Task<List<AlertaLocal>> GetActivasAsync()
    {
        return await _context.AlertasLocales
            .AsNoTracking()
            .Where(a => a.Activa && !a.IsDeleted && (a.FechaFin == null || a.FechaFin > DateTime.UtcNow))
            .OrderByDescending(a => a.Severidad)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<AlertaLocal>> GetAllAsync()
    {
        return await _context.AlertasLocales
            .AsNoTracking()
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<AlertaLocal?> GetByIdAsync(Guid id)
    {
        return await _context.AlertasLocales
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);
    }

    public void Add(AlertaLocal alerta)
    {
        _context.AlertasLocales.Add(alerta);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
