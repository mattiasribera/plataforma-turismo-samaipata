using Microsoft.EntityFrameworkCore;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Services;

/// <summary>
/// EF Core queries of the admin dashboard. Each query runs on its own context from the factory so independent
/// counters can run in parallel.
/// </summary>
public class DashboardReadService : IDashboardReadService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public DashboardReadService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<DashboardStatsDto> GetStatsAsync()
    {
        // Independent counters run in parallel, one context per query (DbContext is not thread-safe).
        using var ctx1 = await _dbFactory.CreateDbContextAsync();
        using var ctx2 = await _dbFactory.CreateDbContextAsync();
        using var ctx3 = await _dbFactory.CreateDbContextAsync();
        using var ctx4 = await _dbFactory.CreateDbContextAsync();
        using var ctx5 = await _dbFactory.CreateDbContextAsync();

        var totalAtractivosTask = ctx1.Atractivos.CountAsync(a => a.DeletedAt == null);
        var totalServiciosTask = ctx2.Servicios.CountAsync(s => s.DeletedAt == null);
        var totalCategoriasTask = ctx3.Categorias.CountAsync(c => c.EsActiva);
        var totalUbicacionesTask = ctx4.Ubicaciones.CountAsync();
        var totalUsuariosTask = ctx5.Usuarios.CountAsync();

        await Task.WhenAll(totalAtractivosTask, totalServiciosTask, totalCategoriasTask, totalUbicacionesTask, totalUsuariosTask);
        var totalAtractivos = await totalAtractivosTask;
        var totalServicios = await totalServiciosTask;
        var totalCategorias = await totalCategoriasTask;
        var totalUbicaciones = await totalUbicacionesTask;
        var totalUsuarios = await totalUsuariosTask;

        using var ctx6 = await _dbFactory.CreateDbContextAsync();
        using var ctx7 = await _dbFactory.CreateDbContextAsync();
        using var ctx8 = await _dbFactory.CreateDbContextAsync();
        using var ctx9 = await _dbFactory.CreateDbContextAsync();

        var atractivosActivosTask = ctx6.Atractivos.CountAsync(a => a.EsActivo && a.DeletedAt == null);
        var atractivosDestacadosTask = ctx7.Atractivos.CountAsync(a => a.EsDestacado && a.DeletedAt == null);
        var serviciosActivosTask = ctx8.Servicios.CountAsync(s => s.EsActivo && s.DeletedAt == null);
        var serviciosDestacadosTask = ctx9.Servicios.CountAsync(s => s.EsDestacado && s.DeletedAt == null);

        await Task.WhenAll(atractivosActivosTask, atractivosDestacadosTask, serviciosActivosTask, serviciosDestacadosTask);
        var atractivosActivos = await atractivosActivosTask;
        var atractivosDestacados = await atractivosDestacadosTask;
        var serviciosActivos = await serviciosActivosTask;
        var serviciosDestacados = await serviciosDestacadosTask;

        // No data source records page visits (no visit table or counter; MetricasVisita only holds the WhatsApp/call
        // clicks posted to /api/v1/telemetria/interaccion), so the visit figures below stay 0 until visit tracking exists.
        using var ctx10 = await _dbFactory.CreateDbContextAsync();
        var visitasTotales = await ctx10.Atractivos
            .AsNoTracking()
            .Where(a => a.DeletedAt == null)
            .SumAsync(a => 0);

        using var ctx11 = await _dbFactory.CreateDbContextAsync();
        var topAtractivos = await ctx11.Atractivos
            .AsNoTracking()
            .Where(a => a.DeletedAt == null)
            .OrderByDescending(a => a.Nombre)
            .Take(5)
            .Select(a => new TopAtractivoDto
            {
                Id = a.Id,
                Nombre = a.Nombre,
                Categoria = new CategoriaNombreDto { Nombre = a.Categoria != null ? a.Categoria.Nombre : "General" },
                VisitasCount = 0
            })
            .ToListAsync();

        var interesDestacado = topAtractivos.FirstOrDefault()?.Nombre ?? "-";

        using var ctx12 = await _dbFactory.CreateDbContextAsync();
        var visitasPorCategoria = await ctx12.Categorias
            .AsNoTracking()
            .Where(c => c.Tipo == "Atractivo" && c.EsActiva)
            .Select(c => new VisitasPorCategoriaDto
            {
                Nombre = c.Nombre,
                Visitas = 0
            })
            .OrderByDescending(v => v.Visitas)
            .Take(6)
            .ToListAsync();

        using var ctx13 = await _dbFactory.CreateDbContextAsync();
        var ultimasEdicionesAtractivos = await ctx13.Atractivos
            .AsNoTracking()
            .Where(a => a.DeletedAt == null)
            .OrderByDescending(a => a.UpdatedAt)
            .Take(5)
            .Select(a => new UltimaEdicionDto
            {
                Id = a.Id,
                Nombre = a.Nombre,
                Tipo = "Atractivo",
                UpdatedAt = a.UpdatedAt
            })
            .ToListAsync();

        using var ctx14 = await _dbFactory.CreateDbContextAsync();
        var ultimasEdicionesServicios = await ctx14.Servicios
            .AsNoTracking()
            .Where(s => s.DeletedAt == null)
            .OrderByDescending(s => s.UpdatedAt)
            .Take(5)
            .Select(s => new UltimaEdicionDto
            {
                Id = s.Id,
                Nombre = s.Nombre,
                Tipo = "Servicio",
                UpdatedAt = s.UpdatedAt
            })
            .ToListAsync();

        var ultimasEdiciones = ultimasEdicionesAtractivos
            .Concat(ultimasEdicionesServicios)
            .OrderByDescending(e => e.UpdatedAt ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc))
            .Take(10)
            .ToList();

        using var ctx15 = await _dbFactory.CreateDbContextAsync();
        var categoriasPorTipo = await ctx15.Categorias
            .AsNoTracking()
            .Where(c => c.EsActiva && c.DeletedAt == null)
            .GroupBy(c => c.Tipo)
            .Select(g => new { Tipo = g.Key, Count = g.Count() })
            // Stable order for the chart: largest groups first, ties by tipo.
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Tipo)
            .Select(x => new CategoriaPorTipoDto
            {
                Tipo = x.Tipo ?? "General",
                Count = x.Count
            })
            .ToListAsync();

        using var ctx16 = await _dbFactory.CreateDbContextAsync();
        var totalDatosUtiles = await ctx16.DatosUtiles.CountAsync();

        // ── Telemetría: Interacciones Turistas ─────────────────────
        var now = DateTime.UtcNow;
        var mesActual = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var mesAnterior = mesActual.AddMonths(-1);

        using var ctx17 = await _dbFactory.CreateDbContextAsync();
        var derivacionesMesActualTask = ctx17.MetricasVisita
            .CountAsync(i => i.CreatedAt >= mesActual);
        using var ctx17a = await _dbFactory.CreateDbContextAsync();
        var derivacionesMesAnteriorTask = ctx17a.MetricasVisita
            .CountAsync(i => i.CreatedAt >= mesAnterior && i.CreatedAt < mesActual);

        using var ctx18 = await _dbFactory.CreateDbContextAsync();
        var topAtractivosTelemetriaTask = ctx18.MetricasVisita
            .AsNoTracking()
            .Where(i => i.Tipo == "Atractivo")
            .GroupBy(i => i.EntidadId)
            .Select(g => new { EntidadId = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(5)
            .Join(ctx18.Atractivos.AsNoTracking(), t => t.EntidadId, a => a.Id,
                (t, a) => new EntidadRankingDto
                {
                    Id = t.EntidadId,
                    Nombre = a.Nombre,
                    TotalInteracciones = t.Total
                })
            .ToListAsync();

        // ctx18a para la segunda query paralela (DbContext no es thread-safe)
        using var ctx18a = await _dbFactory.CreateDbContextAsync();
        var topServiciosTelemetriaTask = ctx18a.MetricasVisita
            .AsNoTracking()
            .Where(i => i.Tipo == "Servicio")
            .GroupBy(i => i.EntidadId)
            .Select(g => new { EntidadId = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(5)
            .Join(ctx18a.Servicios.AsNoTracking(), t => t.EntidadId, s => s.Id,
                (t, s) => new EntidadRankingDto
                {
                    Id = t.EntidadId,
                    Nombre = s.Nombre,
                    TotalInteracciones = t.Total
                })
            .ToListAsync();

        using var ctx19 = await _dbFactory.CreateDbContextAsync();
        var totalWhatsAppTask = ctx19.MetricasVisita
            .CountAsync(i => i.Accion == "WhatsAppClick");

        // ctx19a para segunda query paralela (DbContext no es thread-safe)
        using var ctx19a = await _dbFactory.CreateDbContextAsync();
        var totalLlamadasTask = ctx19a.MetricasVisita
            .CountAsync(i => i.Accion == "LlamadaClick");

        await Task.WhenAll(
            derivacionesMesActualTask, derivacionesMesAnteriorTask,
            topAtractivosTelemetriaTask, topServiciosTelemetriaTask,
            totalWhatsAppTask, totalLlamadasTask
        );

        var derivacionesMesActual = await derivacionesMesActualTask;
        var derivacionesMesAnterior = await derivacionesMesAnteriorTask;
        var topAtractivosTelemetria = await topAtractivosTelemetriaTask;
        var topServiciosTelemetria = await topServiciosTelemetriaTask;
        var totalWhatsApp = await totalWhatsAppTask;
        var totalLlamadas = await totalLlamadasTask;

        return new DashboardStatsDto
        {
            TotalAtractivos = totalAtractivos,
            TotalServicios = totalServicios,
            TotalDatosUtiles = totalDatosUtiles,
            TotalCategorias = totalCategorias,
            TotalUbicaciones = totalUbicaciones,
            TotalUsuarios = totalUsuarios,
            AtractivosActivos = atractivosActivos,
            AtractivosDestacados = atractivosDestacados,
            ServiciosActivos = serviciosActivos,
            ServiciosDestacados = serviciosDestacados,
            VisitasTotales = visitasTotales,
            InteresDestacado = interesDestacado,
            TopAtractivos = topAtractivos,
            VisitasPorCategoria = visitasPorCategoria,
            UltimasEdiciones = ultimasEdiciones,
            CategoriasPorTipo = categoriasPorTipo,
            DerivacionesMesActual = derivacionesMesActual,
            DerivacionesMesAnterior = derivacionesMesAnterior,
            VariacionPorcentual = derivacionesMesAnterior > 0
                ? Math.Round((double)(derivacionesMesActual - derivacionesMesAnterior) / derivacionesMesAnterior * 100, 1)
                : 0,
            TopAtractivosTelemetria = topAtractivosTelemetria,
            TopServiciosTelemetria = topServiciosTelemetria,
            TotalWhatsApp = totalWhatsApp,
            TotalLlamadas = totalLlamadas,
        };
    }

    public async Task<object> GetHeatmapAsync()
    {
        using var ctx = await _dbFactory.CreateDbContextAsync();

        var atractivos = await ctx.MetricasVisita
            .AsNoTracking()
            .Where(i => i.Tipo == "Atractivo")
            .Join(ctx.Atractivos.AsNoTracking().Where(a => a.Latitud != null && a.Longitud != null),
                i => i.EntidadId, a => a.Id,
                (i, a) => new { a.Latitud, a.Longitud })
            .GroupBy(x => new { Lat = x.Latitud!.Value, Lng = x.Longitud!.Value })
            .Select(g => new { g.Key.Lat, g.Key.Lng, Weight = g.Count() })
            .ToListAsync();

        var servicios = await ctx.MetricasVisita
            .AsNoTracking()
            .Where(i => i.Tipo == "Servicio")
            .Join(ctx.Servicios.AsNoTracking().Where(s => s.Latitud != null && s.Longitud != null),
                i => i.EntidadId, s => s.Id,
                (i, s) => new { s.Latitud, s.Longitud })
            .GroupBy(x => new { Lat = x.Latitud!.Value, Lng = x.Longitud!.Value })
            .Select(g => new { g.Key.Lat, g.Key.Lng, Weight = g.Count() })
            .ToListAsync();

        var merged = atractivos.Concat(servicios)
            .GroupBy(x => new { x.Lat, x.Lng })
            .Select(g => new { g.Key.Lat, g.Key.Lng, Weight = g.Sum(x => x.Weight) })
            .ToList();

        var maxWeight = merged.Any() ? merged.Max(x => x.Weight) : 1;

        var features = merged.Select(p => new
        {
            type = "Feature",
            geometry = new { type = "Point", coordinates = new[] { p.Lng, p.Lat } },
            properties = new { weight = p.Weight, weight_norm = Math.Round((double)p.Weight / maxWeight, 2) }
        });

        return new { type = "FeatureCollection", features };
    }
}
