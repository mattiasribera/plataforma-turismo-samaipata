using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;

namespace Samaipata.Infrastructure;

/// <summary>
/// Content for the public demo (<c>DEMO_MODE=true</c>). Attractions are real public places around
/// Samaipata with approximate coordinates; every business, author and review is invented.
/// Runs after <see cref="DatabaseSeeder.SeedAsync"/> and is idempotent.
/// </summary>
public static class DemoContentSeeder
{
    private const string MarkerSlug = "demo-cuevas-samaipata";

    private sealed record AttractionSeed(
        string Slug, string Nombre, string CategoriaSlug, string Descripcion, string DescripcionLarga,
        double Lat, double Lng, string Dificultad, decimal? Precio, string Acceso, bool Destacado, bool Patrimonio);

    private sealed record ServiceSeed(
        string Slug, string Nombre, string CategoriaSlug, string Subcategoria, string Descripcion,
        decimal Desde, decimal Hasta, string Horario, string Direccion, bool Destacado);

    private static readonly AttractionSeed[] Attractions =
    {
        new(MarkerSlug, "Cascadas de Las Cuevas", "naturaleza-senderismo",
            "Tres caídas de agua con pozas para bañarse, a pocos minutos del pueblo.",
            "Un sendero corto a orillas del río conecta tres cascadas con pozas de agua fresca. Es el paseo más popular para el fin de semana: hay áreas de picnic, baños y puestos de comida en la entrada.",
            -18.1790, -63.7330, "Facil", 30m, "Carretera antigua a Santa Cruz (RN7), unos 20 km al este del pueblo.", true, false),
        new("demo-bosque-helechos-gigantes", "Bosque de Helechos Gigantes", "naturaleza-senderismo",
            "Helechos arborescentes de varios metros dentro del Parque Nacional Amboró.",
            "Caminata por el bosque nublado del Amboró entre helechos gigantes, musgos y orquídeas. Se recomienda ir con guía autorizado y salir temprano para evitar la neblina de la tarde.",
            -18.0700, -63.9300, "Moderada", 150m, "Salida en vehículo 4x4 hasta la comunidad de La Yunga, luego a pie.", true, false),
        new("demo-cascada-la-pajcha", "Cascada La Pajcha", "naturaleza-senderismo",
            "Una caída de unos 45 metros sobre una laguna de agua verde.",
            "La cascada cae desde un cañón rocoso a una laguna amplia donde se puede nadar. El camino de tierra es largo, así que conviene combinarla con la Laguna de Quirusillas en el mismo día.",
            -18.3500, -63.9500, "Moderada", 30m, "Camino a San Juan del Rosario, unos 45 km al sur.", true, false),
        new("demo-laguna-quirusillas", "Laguna de Quirusillas", "naturaleza-senderismo",
            "Laguna de altura rodeada de pinos, ideal para un día tranquilo.",
            "Espejo de agua con senderos alrededor, paseos en bote y pesca. El pueblo de Quirusillas ofrece comida casera los fines de semana.",
            -18.3300, -63.9600, "Facil", null, "Camino al sur, pasando La Pajcha.", false, false),
        new("demo-refugio-los-volcanes", "Refugio Los Volcanes", "naturaleza-senderismo",
            "Formaciones de arenisca roja en medio de la selva, con senderos y miradores.",
            "Un valle encerrado por paredes de arenisca roja con forma de volcán. Los senderos pasan por pozas, miradores y bosque húmedo con mucha observación de aves.",
            -18.1000, -63.6000, "Moderada", 100m, "Desvío desde Bermejo sobre la RN7, último tramo en 4x4.", false, false),
        new("demo-museo-arqueologico", "Museo Arqueológico de Samaipata", "patrimonio-historia",
            "Piezas y maquetas que explican El Fuerte y las culturas de la región.",
            "Antes de subir a El Fuerte vale la pena pasar por el museo: tiene cerámica, herramientas y una maqueta del sitio que ayuda a entender lo que se ve arriba.",
            -18.1795, -63.8745, "Facil", 20m, "En el centro del pueblo, a una cuadra de la plaza.", false, true),
        new("demo-plaza-principal", "Plaza Principal de Samaipata", "patrimonio-historia",
            "El corazón del pueblo: casas coloniales, cafés y la iglesia.",
            "Alrededor de la plaza están la iglesia, los cafés y las agencias de turismo. Por la tarde es el punto de encuentro de viajeros y vecinos.",
            -18.1797, -63.8757, "Facil", null, "Centro del pueblo.", false, true),
        new("demo-cuevas-mairana", "Cuevas y miradores del Codo de los Andes", "cuevas-aventura",
            "Miradores sobre el valle y aleros rocosos para explorar con guía.",
            "Ruta de aventura por cerros y aleros rocosos con vista al valle de Samaipata. Se recorre con guía y equipo básico; hay tramos con piedra suelta.",
            -18.2000, -63.8200, "Dificil", 120m, "Salida con agencia desde el pueblo.", false, false),
    };

    private static readonly ServiceSeed[] Services =
    {
        new("demo-hostal-valle-sol", "Hostal Valle del Sol", "hospedaje", "Hostal", "Habitaciones con desayuno y jardín a tres cuadras de la plaza.", 120, 260, "Recepción 24 h", "Calle Bolívar", true),
        new("demo-cabanas-nube", "Cabañas La Nube", "hospedaje", "Cabañas", "Cabañas de madera con chimenea y vista a los cerros.", 300, 550, "Check-in desde las 14:00", "Camino al Fuerte, km 2", true),
        new("demo-eco-lodge-amboro", "Eco Lodge Amboró", "hospedaje", "Lodge", "Lodge ecológico con energía solar y huerta propia.", 400, 800, "Reservas de 8:00 a 20:00", "Comunidad La Yunga", false),
        new("demo-camping-rio", "Camping El Río", "hospedaje", "Camping", "Zona de carpas con baños, duchas calientes y fogatas.", 40, 80, "Todos los días", "Salida a Las Cuevas", false),
        new("demo-hotel-colonial", "Hotel Casa Colonial", "hospedaje", "Hotel", "Casona restaurada con patio interior y piscina.", 350, 700, "Recepción 24 h", "Calle Sucre", false),
        new("demo-posada-andina", "Posada Andina", "hospedaje", "Posada", "Posada familiar con cocina compartida, ideal para mochileros.", 80, 150, "Recepción de 7:00 a 22:00", "Calle Campero", false),
        new("demo-cafe-plaza", "Café de la Plaza", "gastronomia", "Cafetería", "Café de altura, tortas caseras y desayunos frente a la plaza.", 25, 70, "8:00 a 21:00", "Plaza principal", true),
        new("demo-parrilla-fuerte", "Parrilla El Fortín", "gastronomia", "Parrilla", "Carnes a la parrilla y vinos de los valles cruceños.", 60, 180, "12:00 a 23:00", "Calle Bolívar", false),
        new("demo-pizzeria-valle", "Pizzería del Valle", "gastronomia", "Pizzería", "Pizza al horno de barro con ingredientes de la zona.", 45, 120, "18:00 a 23:00", "Calle Arenales", false),
        new("demo-comedor-dona-rosa", "Comedor Doña Rosa", "gastronomia", "Comida típica", "Almuerzos caseros: majadito, sopa de maní y pique.", 20, 45, "11:30 a 15:00", "Mercado municipal", true),
        new("demo-heladeria-nevado", "Heladería El Nevado", "gastronomia", "Heladería", "Helados artesanales de frutas del valle.", 10, 35, "10:00 a 20:00", "Calle Sucre", false),
        new("demo-cerveceria-cerro", "Cervecería Cerro Rojo", "gastronomia", "Bar", "Cerveza artesanal y picadas con música en vivo los sábados.", 30, 100, "17:00 a 01:00", "Calle Campero", false),
    };

    private static readonly (string Autor, string Pais, string Idioma)[] Authors =
    {
        ("Lucía M.", "Bolivia", "es"), ("Diego R.", "Argentina", "es"), ("Camila S.", "Chile", "es"),
        ("Ana P.", "Brasil", "pt"), ("João L.", "Brasil", "pt"), ("Sophie D.", "Francia", "en"),
        ("Michael B.", "Estados Unidos", "en"), ("Valentina G.", "Perú", "es"), ("Martín T.", "Bolivia", "es"),
        ("Emma K.", "Alemania", "en"),
    };

    private static readonly Dictionary<string, string[]> Comments = new()
    {
        ["es"] = new[]
        {
            "Muy lindo lugar, el agua estaba fresquita y el sendero bien señalizado.",
            "Fuimos con guía y valió la pena, aprendimos mucho de la zona.",
            "Hermoso, pero conviene llegar temprano porque se llena el fin de semana.",
            "El camino es un poco largo, pero el paisaje lo compensa.",
            "Ideal para ir en familia, los chicos la pasaron genial.",
            "Volvería sin dudarlo. Lleven repelente y agua.",
        },
        ["en"] = new[]
        {
            "Beautiful spot, well worth the trip from Santa Cruz.",
            "Our guide was great and the views were stunning.",
            "Go early in the morning, it gets busy on weekends.",
        },
        ["pt"] = new[]
        {
            "Lugar lindo, a água estava ótima para nadar.",
            "Vale muito a pena, a trilha é bem tranquila.",
            "Paisagem incrível, recomendo ir com guia.",
        },
    };

    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (await context.Atractivos.AnyAsync(a => a.Slug == MarkerSlug))
            return;

        var categorias = await context.Categorias.ToDictionaryAsync(c => c.Slug, c => c.Id);
        Guid? CategoryId(string slug) => categorias.TryGetValue(slug, out var id) ? id : null;

        var random = new Random(42);
        var now = DateTime.UtcNow;

        var atractivos = Attractions.Select(a => new Atractivo
        {
            Id = Guid.NewGuid(),
            Nombre = a.Nombre,
            Slug = a.Slug,
            CategoriaId = CategoryId(a.CategoriaSlug),
            Descripcion = a.Descripcion,
            DescripcionLarga = a.DescripcionLarga,
            Dificultad = a.Dificultad,
            PrecioAproximado = a.Precio,
            Acceso = a.Acceso,
            MejorEpoca = "Mayo a octubre (época seca)",
            EsDestacado = a.Destacado,
            EsPatrimonio = a.Patrimonio,
            EsActivo = true,
            Latitud = a.Lat,
            Longitud = a.Lng,
            CreatedAt = now,
        }).ToList();
        context.Atractivos.AddRange(atractivos);

        context.Servicios.AddRange(Services.Select(s => new Servicio
        {
            Id = Guid.NewGuid(),
            Nombre = s.Nombre,
            Slug = s.Slug,
            CategoriaId = CategoryId(s.CategoriaSlug),
            Subcategoria = s.Subcategoria,
            Descripcion = s.Descripcion,
            PrecioDesde = s.Desde,
            PrecioHasta = s.Hasta,
            HorarioAtencion = s.Horario,
            Direccion = s.Direccion + ", Samaipata",
            EsDestacado = s.Destacado,
            EsActivo = true,
            // Spread around the town center so the map shows a realistic cluster.
            Latitud = -18.1797 + (random.NextDouble() - 0.5) * 0.008,
            Longitud = -63.8757 + (random.NextDouble() - 0.5) * 0.008,
            CreatedAt = now,
        }));

        var reviewTargets = await context.Atractivos.Where(a => a.Slug == "el-fuerte-samaipata").ToListAsync();
        foreach (var fuerte in reviewTargets.Where(a => a.Latitud == null || a.Longitud == null))
        {
            // Approximate location of El Fuerte, about 9 km east of the town.
            fuerte.Latitud = -18.1770;
            fuerte.Longitud = -63.8190;
            fuerte.EsDestacado = true;
        }
        reviewTargets.AddRange(atractivos);
        foreach (var atractivo in reviewTargets)
        {
            var count = random.Next(4, 8);
            for (var i = 0; i < count; i++)
            {
                var (autor, pais, idioma) = Authors[random.Next(Authors.Length)];
                var options = Comments[idioma];
                context.Resenas.Add(new Resena
                {
                    Id = Guid.NewGuid(),
                    AtractivoId = atractivo.Id,
                    NombreAutor = autor,
                    PaisOrigen = pais,
                    Idioma = idioma,
                    Puntuacion = random.Next(0, 10) < 7 ? 5 : random.Next(3, 5),
                    Comentario = options[random.Next(options.Length)],
                    EsAprobada = true,
                    FechaResena = now.AddDays(-random.Next(1, 180)),
                    CreatedAt = now,
                });
            }
        }

        await context.SaveChangesAsync();
    }
}
