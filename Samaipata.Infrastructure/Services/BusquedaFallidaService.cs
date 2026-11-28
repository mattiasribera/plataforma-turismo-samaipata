using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Services;

/// <summary>EF Core implementation of <see cref="IBusquedaFallidaService"/>.</summary>
public class BusquedaFallidaService : IBusquedaFallidaService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BusquedaFallidaService> _logger;

    public BusquedaFallidaService(ApplicationDbContext context, ILogger<BusquedaFallidaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task RegistrarBusquedaAsync(string termino, string? sessionId = null)
    {
        try
        {
            // Same bound as BusquedaFallidaConfiguration (Termino max length 200).
            var terminoNormalizado = SearchTermNormalizer.Normalize(termino, 200);

            var existente = await _context.BusquedasFallidas
                .FirstOrDefaultAsync(b => b.Termino == terminoNormalizado);

            if (existente != null)
            {
                existente.Conteo += 1;
                existente.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                var busqueda = new BusquedaFallida
                {
                    Termino = terminoNormalizado,
                    SessionId = sessionId,
                    Conteo = 1,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.BusquedasFallidas.Add(busqueda);
            }

            await _context.SaveChangesAsync();
            _logger.LogDebug("Búsqueda fallida registrada: {Termino}", terminoNormalizado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar búsqueda fallida: {Termino}", termino);
        }
    }
}
