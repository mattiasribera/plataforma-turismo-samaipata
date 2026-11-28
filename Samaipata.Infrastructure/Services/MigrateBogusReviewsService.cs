using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure.Services;

public class MigrateBogusReviewsService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MigrateBogusReviewsService> _logger;

    public MigrateBogusReviewsService(IServiceScopeFactory scopeFactory, ILogger<MigrateBogusReviewsService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            var canConnect = await context.Database.CanConnectAsync(cancellationToken);
            if (!canConnect) return;
        }
        catch
        {
            return;
        }

        List<Traduccion> traducciones;
        try
        {
            traducciones = await context.Traducciones
                .Where(t => t.Campo.StartsWith("Resenna_"))
                .ToListAsync(cancellationToken);
        }
        catch
        {
            return;
        }

        if (traducciones.Count == 0)
        {
            _logger.LogInformation("No hay reseñas Bogus para migrar.");
            return;
        }

        var reviewPattern = new System.Text.RegularExpressions.Regex(
            @"^(.+?)\s*\((.+?)\):\s*(.+?)\s*-\s*(\d+)★$",
            System.Text.RegularExpressions.RegexOptions.Compiled
        );

        var groupedByAtractivoAndCountry = traducciones
            .GroupBy(t => new { t.RegistroId, CampoBase = t.Campo.Replace("Resenna_", "") })
            .ToList();

        int created = 0;
        int skipped = 0;
        var random = new Random(42);

        foreach (var group in groupedByAtractivoAndCountry)
        {
            var atractivoId = group.Key.RegistroId;
            var spanishReview = group.FirstOrDefault(t => t.Idioma == "es");
            if (spanishReview == null) continue;

            var match = reviewPattern.Match(spanishReview.Valor);
            if (!match.Success)
            {
                skipped++;
                continue;
            }

            var nombre = match.Groups[1].Value.Trim();
            var pais = match.Groups[2].Value.Trim();
            var comentario = match.Groups[3].Value.Trim();
            var puntuacion = int.Parse(match.Groups[4].Value);

            if (puntuacion < 1 || puntuacion > 5)
            {
                skipped++;
                continue;
            }

            var resena = new Resena
            {
                AtractivoId = atractivoId,
                NombreAutor = nombre,
                PaisOrigen = pais,
                Puntuacion = puntuacion,
                Comentario = comentario,
                Idioma = "es",
                EsAprobada = true,
                FechaResena = DateTime.UtcNow.AddDays(-random.Next(1, 365)),
            };

            context.Set<Resena>().Add(resena);
            created++;
        }

        if (created > 0)
        {
            await context.SaveChangesAsync(cancellationToken);

            var camposAEliminar = traducciones.Select(t => t.Id).ToList();
            var traduccionesAEliminar = await context.Traducciones
                .Where(t => camposAEliminar.Contains(t.Id))
                .ToListAsync(cancellationToken);

            context.Traducciones.RemoveRange(traduccionesAEliminar);
            await context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Migración Bogus completada: {Created} creadas, {Skipped} saltadas, {Total} traducciones eliminadas",
            created, skipped, traducciones.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
