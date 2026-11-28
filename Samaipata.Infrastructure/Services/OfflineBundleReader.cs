using Microsoft.EntityFrameworkCore;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Services;

/// <summary>EF Core queries of the offline bundle.</summary>
public class OfflineBundleReader : IOfflineBundleReader
{
    private readonly ApplicationDbContext _context;

    public OfflineBundleReader(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<Atractivo>> GetAtractivosAsync(string? zonaLower)
    {
        var atractivosQuery = _context.Atractivos
            .AsNoTracking()
            .Include(a => a.Ubicacion)
            .Include(a => a.Categoria)
            .Include(a => a.Imagenes)
            .Include(a => a.AtractivoEtiquetas)
                .ThenInclude(ae => ae.Etiqueta)
            .Where(a => a.EsActivo && a.DeletedAt == null);

        if (zonaLower != null)
        {
            atractivosQuery = atractivosQuery.Where(a =>
                a.Nombre.ToLower().Contains(zonaLower) ||
                (a.Ubicacion != null && a.Ubicacion.Nombre != null && a.Ubicacion.Nombre.ToLower().Contains(zonaLower)));
        }

        return atractivosQuery.ToListAsync();
    }

    public Task<List<Servicio>> GetServiciosAsync(string? zonaLower)
    {
        var serviciosQuery = _context.Servicios
            .AsNoTracking()
            .Include(s => s.Ubicacion)
            .Include(s => s.Categoria)
            .Include(s => s.Imagenes)
            .Where(s => s.EsActivo && s.DeletedAt == null);

        if (zonaLower != null)
        {
            serviciosQuery = serviciosQuery.Where(s =>
                s.Nombre.ToLower().Contains(zonaLower) ||
                (s.Ubicacion != null && s.Ubicacion.Nombre != null && s.Ubicacion.Nombre.ToLower().Contains(zonaLower)));
        }

        return serviciosQuery.ToListAsync();
    }

    public Task<List<AlertaLocal>> GetAlertasActivasAsync(string? zonaLower)
    {
        var alertasQuery = _context.AlertasLocales
            .AsNoTracking()
            .Where(a => a.Activa && a.DeletedAt == null
                && (a.FechaFin == null || a.FechaFin > DateTime.UtcNow));

        if (zonaLower != null)
        {
            // Same matching as atractivos and servicios; alerts without a zone are global.
            alertasQuery = alertasQuery.Where(a =>
                a.ZonaAfectada == null || a.ZonaAfectada == "" || a.ZonaAfectada.ToLower().Contains(zonaLower));
        }

        return alertasQuery
            .OrderByDescending(a => a.Severidad)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
    }
}
