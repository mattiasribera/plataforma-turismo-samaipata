using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Samaipata.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Samaipata.Infrastructure;

public static class DatabaseSeeder
{
    /// <summary>
    /// Test accounts with a well-known password exist only for local development and automated tests.
    /// </summary>
    /// <param name="environmentName">The host environment name.</param>
    /// <returns>True for Development and Testing; false for every other environment.</returns>
    public static bool ShouldSeedTestUsers(string environmentName) =>
        string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether the public demo is enabled (<c>DEMO_MODE</c>). A demo seeds the well-known test accounts
    /// and invented content in any environment, so it must only be turned on for a throwaway database.
    /// </summary>
    /// <param name="flag">The raw <c>DEMO_MODE</c> value.</param>
    /// <returns>True only for an explicit "true" or "1".</returns>
    public static bool IsDemoMode(string? flag) =>
        string.Equals(flag?.Trim(), "true", StringComparison.OrdinalIgnoreCase) || flag?.Trim() == "1";

    /// <summary>
    /// Seeds idempotent reference data. Test accounts are created only when <paramref name="seedTestUsers"/> is true.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="seedTestUsers">Whether to create the E2E test accounts; see <see cref="ShouldSeedTestUsers"/>.</param>
    public static async Task SeedAsync(ApplicationDbContext context, bool seedTestUsers = false)
    {
        // 1. CATEGORÍAS
        if (!await context.Categorias.AnyAsync())
        {
            var categorias = new List<Categoria>
            {
                // Atractivos
                new() { Nombre = "Patrimonio e Historia", Slug = "patrimonio-historia", Icono = "landmark", Color = "#8B4513", OrdenDisplay = 1, EsActiva = true },
                new() { Nombre = "Naturaleza y Senderismo", Slug = "naturaleza-senderismo", Icono = "mountain", Color = "#228B22", OrdenDisplay = 2, EsActiva = true },
                new() { Nombre = "Cuevas y Aventura", Slug = "cuevas-aventura", Icono = "cave", Color = "#4A4A4A", OrdenDisplay = 3, EsActiva = true },
                // Servicios
                new() { Nombre = "Hospedaje", Slug = "hospedaje", Icono = "home", Color = "#FF6B6B", OrdenDisplay = 10, EsActiva = true },
                new() { Nombre = "Gastronomía", Slug = "gastronomia", Icono = "utensils", Color = "#FFA500", OrdenDisplay = 11, EsActiva = true }
            };
            context.Categorias.AddRange(categorias);
            await context.SaveChangesAsync();
        }

        // 2. ETIQUETAS
        if (!await context.Etiquetas.AnyAsync())
        {
            var etiquetas = new List<Etiqueta>
            {
                new() { Nombre = "Patrimonio", Slug = "patrimonio" },
                new() { Nombre = "Naturaleza", Slug = "naturaleza" },
                new() { Nombre = "Familiar", Slug = "familiar" }
            };
            context.Etiquetas.AddRange(etiquetas);
            await context.SaveChangesAsync();
        }

        // 3. UBICACIONES
        if (!await context.Ubicaciones.AnyAsync())
        {
            var ubicaciones = new List<Ubicacion>
            {
                new() { Nombre = "Fortín de Samaipata", Slug = "fortin-de-samaipata", Latitud = -18.151000, Longitud = -63.863000, Direccion = "Camino al Fuerte", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Nombre = "Laicos Hotel Boutique", Slug = "laicos-hotel-boutique", Latitud = -18.153000, Longitud = -63.877000, Direccion = "Calle Principal, Samaipata", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Nombre = "Hostal Camping Samaipata", Slug = "hostal-camping-samaipata", Latitud = -18.152000, Longitud = -63.878000, Direccion = "Av. Omar Torrez", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new() { Nombre = "Restaurant La Casona", Slug = "restaurant-la-casona", Latitud = -18.152500, Longitud = -63.877500, Direccion = "Calle Principal #123", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
            };
            context.Ubicaciones.AddRange(ubicaciones);
            await context.SaveChangesAsync();
        }

        // 4. ATRACTIVOS
        if (!await context.Atractivos.AnyAsync())
        {
            var patrimonioId = await context.Categorias
                .Where(c => c.Slug == "patrimonio-historia")
                .Select(c => c.Id)
                .FirstAsync();
            var ubiFuerte = await context.Ubicaciones
                .Where(u => u.Nombre.Contains("Fortín"))
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            var atractivo = new Atractivo
            {
                Id = Guid.Parse("b9a87a9e-5dcf-435b-85ee-de9b14c0afa3"),
                UbicacionId = ubiFuerte != Guid.Empty ? ubiFuerte : null,
                CategoriaId = patrimonioId,
                Nombre = "El Fuerte de Samaipata",
                Slug = "el-fuerte-samaipata",
                Descripcion = "Monumento arcaico más grande de Sudamérica",
                EsActivo = true,
                CreatedAt = DateTime.UtcNow,
                Imagenes = new List<AtractivoImagen>
                {
                    new() { Id = Guid.NewGuid(), Url = "/uploads/5912864a-5f4d-48d0-b242-7f68a430ed97.jpg", Orden = 0, EsPrincipal = true },
                    new() { Id = Guid.NewGuid(), Url = "https://images.unsplash.com/photo-1580619305218-8423a7ef79b4", Orden = 1, EsPrincipal = false },
                    new() { Id = Guid.NewGuid(), Url = "https://images.unsplash.com/photo-1518709268805-4e9042af9f23", Orden = 2, EsPrincipal = false }
                }
            };
            context.Atractivos.Add(atractivo);
            await context.SaveChangesAsync();
        }

        // 5. SERVICIOS
        if (!await context.Servicios.AnyAsync())
        {
            var hospedajeId = await context.Categorias.Where(c => c.Slug == "hospedaje").Select(c => c.Id).FirstAsync();
            var gastroId = await context.Categorias.Where(c => c.Slug == "gastronomia").Select(c => c.Id).FirstAsync();

            var ubiLaicos = await context.Ubicaciones.Where(u => u.Nombre.Contains("Laicos")).Select(u => u.Id).FirstOrDefaultAsync();
            var ubiCamping = await context.Ubicaciones.Where(u => u.Nombre.Contains("Camping")).Select(u => u.Id).FirstOrDefaultAsync();
            var ubiCasona = await context.Ubicaciones.Where(u => u.Nombre.Contains("Casona")).Select(u => u.Id).FirstOrDefaultAsync();

            var servicios = new List<Servicio>
            {
                new() {
                    Nombre = "Laicos Hotel Boutique", Slug = "laicos-hotel", CategoriaId = hospedajeId,
                    UbicacionId = ubiLaicos != Guid.Empty ? ubiLaicos : null,
                    Descripcion = "Excelente hotel con vista panorámica.",
                    EsActivo = true,
                    CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
                    Imagenes = new List<ServicioImagen>
                    {
                        new() { Id = Guid.NewGuid(), Url = "https://images.unsplash.com/photo-1542718610-a1d656d1884c", Orden = 0, EsPrincipal = true },
                        new() { Id = Guid.NewGuid(), Url = "https://images.unsplash.com/photo-1566073771259-6a8506099945", Orden = 1, EsPrincipal = false },
                        new() { Id = Guid.NewGuid(), Url = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4", Orden = 2, EsPrincipal = false }
                    }
                },
                new() {
                    Nombre = "Hostal Camping Samaipata", Slug = "hostal-camping", CategoriaId = hospedajeId,
                    UbicacionId = ubiCamping != Guid.Empty ? ubiCamping : null,
                    Descripcion = "Ideal para mochileros y amantes de la naturaleza.",
                    EsActivo = true,
                    CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
                },
                new() {
                    Nombre = "Restaurant La Casona", Slug = "restaurant-la-casona", CategoriaId = gastroId,
                    UbicacionId = ubiCasona != Guid.Empty ? ubiCasona : null,
                    Descripcion = "Comida típica cruceña e internacional.",
                    EsActivo = true,
                    CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
                }
            };
            context.Servicios.AddRange(servicios);
            await context.SaveChangesAsync();
        }

        // 5b. NOTICIAS
        if (!await context.Noticias.AnyAsync())
        {
            var noticias = new List<Noticia>
            {
                new()
                {
                    Id = Guid.Parse("a1000000-0000-0000-0000-000000000001"),
                    Titulo = "Samaipata se prepara para la temporada alta de turismo",
                    Slug = "samaipata-temporada-alta-turismo",
                    Resumen = "El municipio de Samaipata ultima detalles para recibir a visitantes nacionales e internacionales en la temporada alta con nuevas rutas y servicios.",
                    ContenidoHtml = "<p>El municipio de Samaipata se encuentra listo para recibir la temporada alta de turismo con una serie de mejoras en infraestructura y servicios. Las autoridades locales han coordinado con operadores turísticos para garantizar una experiencia inolvidable.</p><p>Entre las novedades se incluyen nuevas rutas de senderismo, señalización renovada en el Fuerte de Samaipata y horarios extendidos en los principales puntos de interés.</p>",
                    Estado = EstadoNoticia.Publicado,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1580619305218-8423a7ef79b4?w=800&q=80",
                    CreatedAt = new DateTime(2026, 5, 20, 10, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2026, 5, 20, 10, 0, 0, DateTimeKind.Utc),
                },
                new()
                {
                    Id = Guid.Parse("a1000000-0000-0000-0000-000000000002"),
                    Titulo = "Nuevo mirador natural en la cascada de Cuevas",
                    Slug = "nuevo-mirador-cascada-cuevas",
                    Resumen = "Un nuevo mirador con vistas panorámicas fue habilitado en la cascada de Cuevas, uno de los atractivos naturales más visitados de la región.",
                    ContenidoHtml = "<p>La cascada de Cuevas, uno de los tesoros naturales de Samaipata, cuenta ahora con un nuevo mirador que ofrece vistas panorámicas espectaculares. El acceso ha sido mejorado con escalones de piedra y barandas de seguridad.</p><p>Este proyecto fue ejecutado por la comunidad local en coordinación con la alcaldía municipal, promoviendo el turismo sostenible y la conservación del entorno natural.</p>",
                    Estado = EstadoNoticia.Publicado,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1518709268805-4e9042af9f23?w=800&q=80",
                    CreatedAt = new DateTime(2026, 5, 15, 14, 30, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2026, 5, 15, 14, 30, 0, DateTimeKind.Utc),
                },
                new()
                {
                    Id = Guid.Parse("a1000000-0000-0000-0000-000000000003"),
                    Titulo = "Gastronomía local: cinco nuevos restaurantes abren en Samaipata",
                    Slug = "nuevos-restaurantes-samaipata",
                    Resumen = "La oferta gastronómica de Samaipata se expande con cinco nuevos restaurantes que fusionan sabores tradicionales con técnicas contemporáneas.",
                    ContenidoHtml = "<p>La escena gastronómica de Samaipata vive un momento de efervescencia con la apertura de cinco nuevos restaurantes que prometen deleitar a locales y visitantes. Desde cocina tradicional cruceña hasta fusión contemporánea, la variedad es el denominador común.</p><p>Los nuevos establecimientos están ubicados en el centro histórico y en las afueras del pueblo, ofreciendo experiencias culinarias que aprovechan ingredientes locales de temporada.</p>",
                    Estado = EstadoNoticia.Publicado,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?w=800&q=80",
                    CreatedAt = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc),
                },
                new()
                {
                    Id = Guid.Parse("a1000000-0000-0000-0000-000000000004"),
                    Titulo = "El Fuerte de Samaipata recibe reconocimiento internacional",
                    Slug = "fuerte-samaipata-reconocimiento-internacional",
                    Resumen = "El sitio arqueológico del Fuerte de Samaipata fue destacado por la UNESCO como ejemplo de conservación patrimonial en Sudamérica.",
                    ContenidoHtml = "<p>El Fuerte de Samaipata, declarado Patrimonio de la Humanidad por la UNESCO, ha recibido un reconocimiento internacional por las labores de conservación y preservación realizadas por el municipio y la comunidad local.</p><p>Este reconocimiento coloca a Samaipata en el mapa del turismo cultural mundial y se espera un incremento significativo de visitantes interesados en la historia y arqueología de la región.</p>",
                    Estado = EstadoNoticia.Publicado,
                    ImagenPrincipalUrl = "https://images.unsplash.com/photo-1580619305218-8423a7ef79b4?w=800&q=80",
                    CreatedAt = new DateTime(2026, 5, 5, 16, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2026, 5, 5, 16, 0, 0, DateTimeKind.Utc),
                },
            };
            context.Noticias.AddRange(noticias);
            await context.SaveChangesAsync();
        }

        if (seedTestUsers)
            await SeedTestUsersAsync(context);

        // 6. UNIFICACIÓN DE CATEGORÍAS (Cura de Datos)
        // a. Aventura -> Cuevas y Aventura
        var catAventura = await context.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Aventura" || c.Slug == "aventura");
        var catCuevasAventura = await context.Categorias.FirstOrDefaultAsync(c => c.Slug == "cuevas-aventura");

        if (catAventura != null && catCuevasAventura != null)
        {
            var atractivosAventura = await context.Atractivos.IgnoreQueryFilters().Where(a => a.CategoriaId == catAventura.Id).ToListAsync();
            foreach (var a in atractivosAventura) a.CategoriaId = catCuevasAventura.Id;

            var serviciosAventura = await context.Servicios.IgnoreQueryFilters().Where(s => s.CategoriaId == catAventura.Id).ToListAsync();
            foreach (var s in serviciosAventura) s.CategoriaId = catCuevasAventura.Id;

            await context.SaveChangesAsync();
            context.Categorias.Remove(catAventura);
            await context.SaveChangesAsync();
        }

        // b. Naturaleza -> Naturaleza y Senderismo
        var catNaturaleza = await context.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Naturaleza" || c.Slug == "naturaleza");
        var catNaturalezaSenderismo = await context.Categorias.FirstOrDefaultAsync(c => c.Slug == "naturaleza-senderismo");

        if (catNaturaleza != null && catNaturalezaSenderismo != null)
        {
            var atractivosNat = await context.Atractivos.IgnoreQueryFilters().Where(a => a.CategoriaId == catNaturaleza.Id).ToListAsync();
            foreach (var a in atractivosNat) a.CategoriaId = catNaturalezaSenderismo.Id;

            var serviciosNat = await context.Servicios.IgnoreQueryFilters().Where(s => s.CategoriaId == catNaturaleza.Id).ToListAsync();
            foreach (var s in serviciosNat) s.CategoriaId = catNaturalezaSenderismo.Id;

            await context.SaveChangesAsync();
            context.Categorias.Remove(catNaturaleza);
            await context.SaveChangesAsync();
        }

        // 10. RUTA RN7 - TRAMOS
        // Rough placeholder geometry for a brand-new database only. Never runs when RoadSegments has data or
        // when legacy RutaTramos rows exist (the AddRoadSegments migration copies those), so the real drawn
        // road is never overwritten.
        if (!await context.RoadSegments.AnyAsync() && !await context.RutaTramos.IgnoreQueryFilters().AnyAsync())
        {
            var tramos = new List<RutaTramo>
            {
                new() { ZonaId = "sc-la-guardia", Label = "Santa Cruz → La Guardia", Orden = 1, CoordenadasJson = "[[-17.870,-63.294],[-17.875,-63.301],[-17.880,-63.308],[-17.885,-63.315],[-17.889,-63.322],[-17.892,-63.328],[-17.895,-63.333]]" },
                new() { ZonaId = "la-guardia-el-torno", Label = "La Guardia → El Torno", Orden = 2, CoordenadasJson = "[[-17.895,-63.333],[-17.898,-63.340],[-17.902,-63.348],[-17.907,-63.356],[-17.912,-63.364],[-17.917,-63.372],[-17.921,-63.380],[-17.926,-63.388],[-17.930,-63.396],[-17.934,-63.404],[-17.938,-63.412],[-17.942,-63.420],[-17.946,-63.428],[-17.950,-63.436],[-17.954,-63.444],[-17.957,-63.452],[-17.960,-63.460],[-17.963,-63.468],[-17.966,-63.476],[-17.968,-63.483],[-17.970,-63.490]]" },
                new() { ZonaId = "el-torno-angostura", Label = "El Torno → La Angostura", Orden = 3, CoordenadasJson = "[[-17.970,-63.490],[-17.974,-63.497],[-17.979,-63.504],[-17.984,-63.511],[-17.989,-63.518],[-17.994,-63.525],[-18.000,-63.532],[-18.006,-63.539],[-18.012,-63.545],[-18.018,-63.551],[-18.024,-63.557],[-18.030,-63.563],[-18.036,-63.569],[-18.042,-63.575],[-18.048,-63.581],[-18.054,-63.587],[-18.060,-63.593],[-18.066,-63.599],[-18.072,-63.605],[-18.078,-63.611],[-18.084,-63.617],[-18.090,-63.623],[-18.095,-63.629],[-18.099,-63.634]]" },
                new() { ZonaId = "angostura-bermejo", Label = "La Angostura → Bermejo", Orden = 4, CoordenadasJson = "[[-18.099,-63.634],[-18.103,-63.640],[-18.107,-63.646],[-18.111,-63.652],[-18.115,-63.658],[-18.119,-63.664],[-18.123,-63.670],[-18.126,-63.676],[-18.129,-63.682],[-18.132,-63.688],[-18.135,-63.694],[-18.138,-63.700],[-18.141,-63.706],[-18.144,-63.712],[-18.147,-63.718],[-18.150,-63.724],[-18.153,-63.730],[-18.156,-63.736],[-18.159,-63.742],[-18.162,-63.748],[-18.165,-63.754],[-18.168,-63.760],[-18.171,-63.766],[-18.174,-63.772]]" },
                new() { ZonaId = "bermejo-cuevas", Label = "Bermejo → Las Cuevas", Orden = 5, CoordenadasJson = "[[-18.174,-63.772],[-18.176,-63.778],[-18.178,-63.784],[-18.180,-63.790],[-18.182,-63.796],[-18.184,-63.802],[-18.186,-63.808],[-18.188,-63.814],[-18.190,-63.820],[-18.192,-63.826],[-18.194,-63.832],[-18.196,-63.838],[-18.198,-63.844],[-18.200,-63.850],[-18.202,-63.856],[-18.204,-63.862]]" },
                new() { ZonaId = "cuevas-samaipata", Label = "Las Cuevas → Samaipata", Orden = 6, CoordenadasJson = "[[-18.204,-63.862],[-18.202,-63.858],[-18.200,-63.854],[-18.198,-63.850],[-18.196,-63.846],[-18.194,-63.842],[-18.192,-63.838],[-18.190,-63.834],[-18.188,-63.830],[-18.186,-63.826],[-18.184,-63.822],[-18.182,-63.818],[-18.180,-63.814],[-18.178,-63.810],[-18.176,-63.806],[-18.174,-63.802],[-18.172,-63.798],[-18.170,-63.794],[-18.168,-63.790],[-18.166,-63.786],[-18.164,-63.782],[-18.162,-63.778],[-18.160,-63.774],[-18.158,-63.770],[-18.156,-63.766],[-18.154,-63.762],[-18.152,-63.758],[-18.150,-63.754],[-18.148,-63.750],[-18.146,-63.746],[-18.144,-63.742],[-18.142,-63.738],[-18.140,-63.734],[-18.138,-63.730],[-18.136,-63.726],[-18.134,-63.722],[-18.132,-63.718],[-18.130,-63.714],[-18.128,-63.710],[-18.126,-63.706],[-18.124,-63.702],[-18.122,-63.698],[-18.120,-63.694],[-18.118,-63.690],[-18.116,-63.686],[-18.114,-63.682],[-18.112,-63.678],[-18.110,-63.674],[-18.108,-63.670],[-18.106,-63.666],[-18.104,-63.662],[-18.102,-63.658],[-18.100,-63.654],[-18.098,-63.650],[-18.096,-63.646],[-18.094,-63.642],[-18.092,-63.638],[-18.090,-63.634],[-18.088,-63.630],[-18.086,-63.626],[-18.084,-63.622],[-18.082,-63.618],[-18.080,-63.614],[-18.078,-63.610],[-18.076,-63.606],[-18.074,-63.602],[-18.072,-63.598],[-18.070,-63.594],[-18.068,-63.590],[-18.066,-63.586],[-18.064,-63.582],[-18.062,-63.578],[-18.060,-63.574],[-18.058,-63.570],[-18.056,-63.566],[-18.054,-63.562],[-18.052,-63.558],[-18.050,-63.554],[-18.048,-63.550],[-18.046,-63.546],[-18.044,-63.542],[-18.042,-63.538],[-18.040,-63.534],[-18.038,-63.530],[-18.036,-63.526],[-18.034,-63.522],[-18.032,-63.518],[-18.030,-63.514],[-18.028,-63.510],[-18.026,-63.506],[-18.024,-63.502],[-18.022,-63.498],[-18.020,-63.494],[-18.018,-63.490],[-18.016,-63.486],[-18.014,-63.482],[-18.012,-63.478],[-18.010,-63.474],[-18.008,-63.470],[-18.006,-63.466],[-18.004,-63.462],[-18.002,-63.458],[-18.000,-63.454],[-17.998,-63.450],[-17.996,-63.446],[-17.994,-63.442],[-17.992,-63.438],[-17.990,-63.434],[-17.988,-63.430],[-17.986,-63.426],[-17.984,-63.422],[-17.982,-63.418],[-17.980,-63.414],[-17.978,-63.410],[-17.976,-63.406],[-17.974,-63.402],[-17.972,-63.398],[-17.970,-63.394],[-17.968,-63.390],[-17.966,-63.386],[-17.964,-63.382],[-17.962,-63.378],[-17.960,-63.374],[-17.958,-63.370],[-17.956,-63.366],[-17.954,-63.362],[-17.952,-63.358],[-17.950,-63.354],[-17.948,-63.350],[-17.946,-63.346],[-17.944,-63.342],[-17.942,-63.338],[-17.940,-63.334],[-17.938,-63.330],[-17.936,-63.326],[-17.934,-63.322],[-17.932,-63.318],[-17.930,-63.314],[-17.928,-63.310],[-17.926,-63.306],[-17.924,-63.302],[-17.922,-63.298],[-17.920,-63.294],[-17.918,-63.290],[-17.916,-63.286],[-17.914,-63.282],[-17.912,-63.278],[-17.910,-63.274],[-17.908,-63.270],[-17.906,-63.266],[-17.904,-63.262],[-17.902,-63.258],[-17.900,-63.254],[-17.898,-63.250],[-17.896,-63.246],[-17.894,-63.242],[-17.892,-63.238],[-17.890,-63.234],[-17.888,-63.230],[-17.886,-63.226],[-17.884,-63.222],[-17.882,-63.218],[-17.880,-63.214],[-17.878,-63.210],[-17.876,-63.206],[-17.874,-63.202],[-17.872,-63.198],[-17.870,-63.194]]" },
            };
            var now = DateTime.UtcNow;
            foreach (var tramo in tramos)
            {
                var error = RoadSegment.TryCreateGeometryFromJson(tramo.CoordenadasJson, out var geometry);
                if (error != null)
                    throw new InvalidOperationException($"Seed segment {tramo.ZonaId}: {error}");

                context.RoadSegments.Add(new RoadSegment
                {
                    ZonaId = tramo.ZonaId, Label = tramo.Label, Orden = tramo.Orden, Geom = geometry!,
                    Version = 1, CreatedAt = now
                });
                context.RoadSegmentRevisions.Add(new RoadSegmentRevision
                {
                    ZonaId = tramo.ZonaId, Version = 1, Label = tramo.Label, Orden = tramo.Orden,
                    Geom = (LineString)geometry!.Copy(), CreatedAt = now, CreatedBy = "seed"
                });
            }
            await context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Creates the E2E test accounts (upsert by email — no destructive delete).
    /// Never call this outside Development or Testing: the password is public in the repository.
    /// </summary>
    private static async Task SeedTestUsersAsync(ApplicationDbContext context)
    {
        var editorEmail = "editor@test.com";
        var adminEmail = "admin@test.com";

        var existingEditor = await context.Usuarios.FirstOrDefaultAsync(u => u.Email == editorEmail);
        if (existingEditor == null)
        {
            var editor = new Usuario
            {
                Id = Guid.NewGuid(),
                Nombre = "Editor Test",
                Email = editorEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123", workFactor: 12),
                Rol = UserRole.Editor,
                EsActivo = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            context.Usuarios.Add(editor);
        }

        var existingAdmin = await context.Usuarios.FirstOrDefaultAsync(u => u.Email == adminEmail);
        if (existingAdmin == null)
        {
            var admin = new Usuario
            {
                Id = Guid.NewGuid(),
                Nombre = "Admin Test",
                Email = adminEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123", workFactor: 12),
                Rol = UserRole.SuperAdmin,
                EsActivo = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            context.Usuarios.Add(admin);
        }

        await context.SaveChangesAsync();
    }
}