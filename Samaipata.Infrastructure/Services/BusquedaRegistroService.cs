using Microsoft.Extensions.Logging;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Services;

/// <summary>EF Core implementation of <see cref="IBusquedaRegistroService"/>: one row per search with results.</summary>
public class BusquedaRegistroService : IBusquedaRegistroService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BusquedaRegistroService> _logger;

    public BusquedaRegistroService(ApplicationDbContext context, ILogger<BusquedaRegistroService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task RegistrarAsync(string termino, int totalResultados)
    {
        try
        {
            var terminoNormalizado = SearchTermNormalizer.Normalize(termino, BusquedaRegistro.TerminoMaxLength);

            _context.BusquedasRegistradas.Add(new BusquedaRegistro
            {
                Termino = terminoNormalizado,
                TotalResultados = totalResultados
            });

            await _context.SaveChangesAsync();
            _logger.LogDebug("Búsqueda registrada: {Termino} ({Total} resultados)", terminoNormalizado, totalResultados);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar búsqueda: {Termino}", termino);
        }
    }
}
