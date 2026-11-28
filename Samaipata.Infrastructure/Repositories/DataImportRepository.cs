using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class DataImportRepository : IDataImportRepository
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public DataImportRepository(IDbContextFactory<ApplicationDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<HealthResult> GetHealthAsync()
    {
        await using var ctx = await _dbFactory.CreateDbContextAsync();
        var atractivos = await ctx.Atractivos.AsNoTracking()
            .Select(a => new { a.Nombre, a.Slug, Type = "Atractivo", IsActive = a.EsActivo }).ToListAsync();
        var servicios = await ctx.Servicios.AsNoTracking()
            .Select(s => new { s.Nombre, s.Slug, Type = "Servicio", IsActive = s.EsActivo }).ToListAsync();
        var routes = atractivos.Concat(servicios).OrderBy(x => x.Type).ThenBy(x => x.Nombre).Cast<object>().ToList();

        return new HealthResult
        {
            TotalAtractivos = atractivos.Count, TotalServicios = servicios.Count,
            DatabaseStatus = "Online", Timestamp = DateTime.UtcNow, Routes = routes
        };
    }

    public async Task<ImportResult> NuclearResetAsync()
    {
        await using var ctx = await _dbFactory.CreateDbContextAsync();
        await using var tx = await ctx.Database.BeginTransactionAsync();
        var logs = new List<string>();

        try
        {
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM AtractivoEtiquetas");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM AtractivoImagenes");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM ServicioImagenes");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM DatosUtiles");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM ItinerarioItems");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Itinerarios");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM InteresesUsuarios");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Atractivos");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Servicios");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Etiquetas");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Categorias");
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Ubicaciones");
            logs.Add("Base de datos vaciada completamente.");

            await DatabaseSeeder.SeedAsync(ctx);
            logs.Add("DatabaseSeeder ejecutado con éxito.");

            await SetupInitialDataInternal(ctx, logs);
            await SetupServicesDataInternal(ctx, logs);
            logs.Add("Setup de Importación completado (Carruseles inyectados).");

            var slugs = await ctx.Atractivos.Select(a => a.Slug).ToListAsync();
            await tx.CommitAsync();

            return new ImportResult { Success = true, Logs = logs, Slugs = slugs };
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new ImportResult { Success = false, Logs = logs, ErrorMessage = ex.Message };
        }
    }

    public async Task<ImportResult> SetupInitialDataAsync()
    {
        await using var ctx = await _dbFactory.CreateDbContextAsync();
        var logs = new List<string>();
        try { await SetupInitialDataInternal(ctx, logs); return new ImportResult { Success = true, Logs = logs }; }
        catch (Exception ex) { return new ImportResult { Success = false, Logs = logs, ErrorMessage = ex.Message }; }
    }

    public async Task<ImportResult> SetupServicesDataAsync()
    {
        await using var ctx = await _dbFactory.CreateDbContextAsync();
        var logs = new List<string>();
        try { await SetupServicesDataInternal(ctx, logs); return new ImportResult { Success = true, Logs = logs }; }
        catch (Exception ex) { return new ImportResult { Success = false, Logs = logs, ErrorMessage = ex.Message }; }
    }

    private static async Task SetupInitialDataInternal(ApplicationDbContext ctx, List<string> logs)
    {
        var categoriasBase = new[] { ("Naturaleza", "naturaleza"), ("Arqueología", "arqueologia"),
            ("Aventura", "aventura"), ("Gastronomía", "gastronomia"), ("Hospedaje", "hospedaje") };

        var categorias = new List<Categoria>();
        foreach (var (nombre, slug) in categoriasBase)
        {
            if (!await ctx.Categorias.AnyAsync(c => c.Nombre == nombre))
            {
                var cat = new Categoria { Id = Guid.NewGuid(), Nombre = nombre, Slug = slug, EsActiva = true };
                ctx.Categorias.Add(cat);
                categorias.Add(cat);
                logs.Add($"Categoría '{nombre}' creada.");
            }
        }
        await ctx.SaveChangesAsync();
        var cats = await ctx.Categorias.ToListAsync();

        await ctx.Database.ExecuteSqlRawAsync("DELETE FROM AtractivoImagenes");
        await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Atractivos");
        logs.Add("Tablas de Atractivos e Imágenes limpiadas.");

        var data = new (string Nombre, string Cat, double Lat, double Lng, string Desc)[]
        {
            ("El Fuerte de Samaipata", "Arqueología", -18.1764, -63.8188, "La roca tallada más grande del mundo, patrimonio de la humanidad."),
            ("Cascadas de Cuevas", "Naturaleza", -18.1856, -63.7142, "Hermosas caídas de agua con pozas naturales para nadar."),
            ("Codo de los Andes", "Aventura", -18.2167, -63.8333, "Punto donde la cordillera de los Andes dobla hacia el sur, vistas impresionantes."),
            ("Velo de la Novia", "Naturaleza", -18.1900, -63.7200, "Cascada icónica rodeada de exuberante vegetación."),
            ("La Pajcha", "Naturaleza", -18.2500, -63.9500, "Hermosa cascada con un microclima único y área de camping."),
            ("Parque Nacional Amboró", "Naturaleza", -18.1000, -63.7500, "Uno de los parques con mayor biodiversidad del mundo."),
            ("Museo Arqueológico", "Arqueología", -18.1798, -63.8755, "Recinto que guarda la historia y hallazgos del Fuerte."),
            ("Mirador de la Torre", "Aventura", -18.1850, -63.8800, "Vista panorámica espectacular de todo el pueblo de Samaipata."),
            ("Sendero los Helechos", "Aventura", -18.1500, -63.8000, "Caminata por bosques nublados con helechos gigantes milenarios."),
            ("Zoológico El Refugio", "Naturaleza", -18.1700, -63.8600, "Refugio de fauna silvestre rescatada de la zona.")
        };

        var atractivos = new List<Atractivo>();
        foreach (var item in data)
        {
            var catObj = cats.FirstOrDefault(c => c.Nombre == item.Cat) ?? cats.First();
            var ubicacion = new Ubicacion
            { Id = Guid.NewGuid(), Nombre = item.Nombre, Latitud = item.Lat, Longitud = item.Lng, Direccion = "Samaipata, Santa Cruz" };
            ctx.Ubicaciones.Add(ubicacion);

            var galleryUrls = new List<string>
            {
                "https://images.unsplash.com/photo-1596402184320-417d717867cd?auto=format&fit=crop&q=80&w=800",
                "https://images.unsplash.com/photo-1580619305218-8423a7ef79b4?auto=format&fit=crop&q=80&w=800",
                "https://images.unsplash.com/photo-1518709268805-4e9042af9f23?auto=format&fit=crop&q=80&w=800"
            };
            if (item.Nombre.Contains("Fuerte"))
                galleryUrls[0] = "/uploads/5912864a-5f4d-48d0-b242-7f68a430ed97.jpg";

            var atractivo = new Atractivo
            {
                Id = Guid.NewGuid(), Nombre = item.Nombre, Slug = GenerateSlug(item.Nombre),
                Descripcion = item.Desc, DescripcionLarga = item.Desc + " Un destino imperdible para cualquier viajero que visite Samaipata.",
                Latitud = item.Lat, Longitud = item.Lng, CategoriaId = catObj.Id, UbicacionId = ubicacion.Id,
                EsActivo = true, CreatedAt = DateTime.UtcNow
            };

            int orden = 0;
            foreach (var url in galleryUrls)
                atractivo.Imagenes.Add(new AtractivoImagen { Id = Guid.NewGuid(), Url = url, Orden = orden++, EsPrincipal = false });
            if (atractivo.Imagenes.Any()) atractivo.Imagenes.First().EsPrincipal = true;

            ctx.Atractivos.Add(atractivo);
            atractivos.Add(atractivo);
            logs.Add($"Atractivo '{item.Nombre}' y su ubicación creados con {orden} imágenes.");
        }

        await ctx.SaveChangesAsync();
    }

    private static async Task SetupServicesDataInternal(ApplicationDbContext ctx, List<string> logs)
    {
        var catsNames = new[] { "Gastronomía", "Hospedaje" };
        foreach (var name in catsNames)
        {
            if (!await ctx.Categorias.AnyAsync(c => c.Nombre == name))
            {
                ctx.Categorias.Add(new Categoria { Id = Guid.NewGuid(), Nombre = name, Slug = GenerateSlug(name), EsActiva = true });
                logs.Add($"Categoría '{name}' creada.");
            }
        }
        await ctx.SaveChangesAsync();
        var cats = await ctx.Categorias.ToListAsync();

        await ctx.Database.ExecuteSqlRawAsync("DELETE FROM ServicioImagenes");
        await ctx.Database.ExecuteSqlRawAsync("DELETE FROM Servicios");
        logs.Add("Tablas de Servicios e Imágenes limpiadas.");

        var servicesData = new (string Nombre, string Cat, string Sub, double Lat, double Lng, string Desc, decimal Pd, decimal Ph, string Wa, bool Pet, string Horario)[]
        {
            ("La Boheme", "Gastronomía", "Café/Bar", -18.1793, -63.8752, "El punto de encuentro más icónico frente a la plaza.", 25m, 120m, "59170001234", true, "10:00 - 02:00"),
            ("El Pueblito Hotel", "Hospedaje", "Hotel Boutique", -18.1812, -63.8735, "Un hotel temático colonial que es un pueblo en sí mismo.", 450m, 950m, "59170002345", false, "24 Horas"),
            ("Café de los Deseos", "Gastronomía", "Cafetería", -18.1790, -63.8760, "Café acogedor con una pared llena de deseos de viajeros.", 15m, 60m, "59170003456", true, "09:00 - 22:00"),
            ("Tierra Libre", "Gastronomía", "Restaurante", -18.1785, -63.8765, "Cocina consciente y cultural en un ambiente relajado.", 35m, 90m, "59170004567", true, "12:00 - 23:00")
        };

        foreach (var s in servicesData)
        {
            var catObj = cats.FirstOrDefault(c => c.Nombre == s.Cat) ?? cats.First();
            var ubicacion = new Ubicacion
            { Id = Guid.NewGuid(), Nombre = s.Nombre, Latitud = s.Lat, Longitud = s.Lng, Direccion = "Samaipata, Casco Viejo" };
            ctx.Ubicaciones.Add(ubicacion);

            var servicio = new Servicio
            {
                Id = Guid.NewGuid(), Nombre = s.Nombre, Slug = GenerateSlug(s.Nombre), Subcategoria = s.Sub,
                Descripcion = s.Desc, PrecioDesde = s.Pd, PrecioHasta = s.Ph, WhatsApp = s.Wa,
                HorarioAtencion = s.Horario,
                Latitud = s.Lat, Longitud = s.Lng, CategoriaId = catObj.Id, UbicacionId = ubicacion.Id,
                EsActivo = true, EsDestacado = true, CreatedAt = DateTime.UtcNow
            };

            var galleryUrls = new List<string>
            {
                "https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&q=80&w=800",
                "https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&q=80&w=800",
                "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?auto=format&fit=crop&q=80&w=800"
            };

            int orden = 0;
            foreach (var url in galleryUrls)
                servicio.Imagenes.Add(new ServicioImagen { Id = Guid.NewGuid(), Url = url, Orden = orden++, EsPrincipal = false });
            if (servicio.Imagenes.Any()) servicio.Imagenes.First().EsPrincipal = true;

            ctx.Servicios.Add(servicio);
            logs.Add($"Servicio '{s.Nombre}' inyectado con {orden} imágenes.");
        }

        await ctx.SaveChangesAsync();
    }

    private static string GenerateSlug(string phrase)
    {
        var str = phrase.ToLower();
        str = Regex.Replace(str, @"[^a-z0-9\s-]", "");
        str = Regex.Replace(str, @"\s+", " ").Trim();
        str = str[..Math.Min(str.Length, 45)].Trim();
        str = Regex.Replace(str, @"\s", "-");
        return str;
    }
}
