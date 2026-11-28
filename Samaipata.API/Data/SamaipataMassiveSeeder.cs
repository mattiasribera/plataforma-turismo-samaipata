using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;
using Bogus;

namespace Samaipata.API.Data;

public static class SamaipataMassiveSeeder
{
    private static readonly string[] NombresAtractivos = {
        "Cascada Escondida de los Valles", "Mirador del Condor", "Cueva del Diablo",
        "Laguna Azul Andina", "Sendero del Puma", "Ruinas Coloniales de Santa Cruz",
        "Aldea Ecologica El Rodeo", "Pozo Azul Natural", "Cerro de la Cruz Sagrada",
        "Bosque Nublado de Samaipata", "Rio Cristalino de la Montana", "Valle de los Frailes",
        "Parque Natural Tierras Altas", "Cascada Tres Vueltas", "Pico Nevado del Oriente",
        "Gruta de San Jose", "Camino Inca Restaurado", "Reserva de Aves Tropicales",
        "Laguna Verde Esmeralda", "Mirador Panoramico 360", "Tunel de la Niebla",
        "Canon del Rio Grande", "Selva Nativa Protegida", "Cascada El Angel",
        "Monte San Juan Bautista", "Senda de las Orquideas", "Centro Historico",
        "Plaza de Armas Colonial", "Museo de la Ciudad", "Iglesia del Sagrado Corazon",
        "Parque Nacional Los Chaparrales", "Sendero de los Aborigenes", "Rio de las Piedras",
        "Valle Florido de Primavera", "Colina de la Luna", "Cueva de los Murcielagos",
        "Reserva de Conservacion", "Jardin Botanico Andino", "Laguna de los Flamencos",
        "Camino de los Arrieros", "Albergue Historico", "Pico El Sol",
        "Mirador de las Nubes", "Cascada Corona de Agua", "Senda del Peregrino",
        "Valle del Silencio", "Canon de la Muerte", "Lago Escondido", "Montana Rusa"
    };

    private static readonly string[] DescripcionesCortas = {
        "Un lugar magico donde la naturaleza muestra su poder", "Descubre secretos milenarios en este paraiso oculto",
        "La mejor vista de toda la region desde lo alto", "Un refugio de paz rodeado de flora y fauna indigenous",
        "Historia y naturaleza se unen en este destino unico", "Donde el cielo toca la tierra",
        "Una experiencia transformadora en contacto con la naturaleza", "El secreto mejor guardado de la zona",
        "Un viaje al pasado en el corazon de la montana", "Belleza natural que te deja sin aliento"
    };

    private static readonly string[] DescripcionesLargas = {
        "Este increible lugar ofrece una experiencia unica para los amantes de la naturaleza. Con senderos rodeados de vegetacion tropical y cascadas cristalinas, cada paso revela un nuevo misterio. Los visitantes pueden disfrutar de banos naturales en aguas termales y explorar grutas prehistoricas con formaciones rocosas impressionantes.",
        "Ubicado en las alturas andinas, este destino ofrece vistas panoramicas que quitan el aliento. El clima fresco y la tranquilidad del lugar lo convierten en el escape perfecto del bullicio de la ciudad. Los turistas pueden practicar senderismo, observar aves exoticas y disfrutar de picnics en areas designadas.",
        "Un patrimonio historico que data de la epoca colonial. Los muros de piedra cuentan historias de civilizaciones pasadas. Los visitantes pueden explorar las ruinas con guias especializados y aprender sobre las tradiciones locales.",
        "La naturaleza en su maxima expresion. Este lugar protegido alberga cientos de especies de plantas y animales en peligro de extincion. Los biologos ofrecen tours educativos y los fotografos encuentran escenarios perfectos para sus capturas.",
        "Un destino perfecto para familias. Las instalaciones incluyen areas de juegos, restaurantes con comida local y servicio de guias bilingues. Los ninos pueden aprender sobre la naturaleza mientras se divierten."
    };

    private static readonly string[] UbicacionesNombres = {
        "Samaipata Centro", "Valle de las Flores", "Rio Abajo", "Cerro Grande",
        "Camino al Norte", "Sector El Pueblo", "Zona Turistica", "Barrio Colonial"
    };

    public static async Task SeedMassiveDataAsync(ApplicationDbContext context, ILogger? logger = null)
    {
        var hasData = await context.Atractivos.AnyAsync();
        if (hasData)
        {
            logger?.LogInformation("[Seed] La base de datos ya tiene datos. Omitiendo seeding masivo.");
            return;
        }

        logger?.LogInformation("[Seed] Iniciando generación masiva de datos...");

        var faker = new Faker("es");

        var categorias = await context.Categorias.ToListAsync();
        var ubicaciones = await context.Ubicaciones.ToListAsync();

        var random = new Random(42);

        if (ubicaciones.Count < 20)
        {
            var nuevasUbicaciones = new List<Ubicacion>();
            for (int i = 0; i < 20; i++)
            {
                nuevasUbicaciones.Add(new Ubicacion
                {
                    Id = Guid.NewGuid(),
                    Nombre = UbicacionesNombres[i % UbicacionesNombres.Length] + " " + (i + 1),
                    Slug = "ubicacion-" + (i + 1),
                    Latitud = -18.15 + (random.NextDouble() * 0.1 - 0.05),
                    Longitud = -63.86 + (random.NextDouble() * 0.1 - 0.05),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            context.Ubicaciones.AddRange(nuevasUbicaciones);
            await context.SaveChangesAsync();
            ubicaciones = await context.Ubicaciones.ToListAsync();
        }

        var atractivos = new List<Atractivo>();
        var atractivosCreados = new List<(Guid Id, string Nombre)>();

        for (int i = 0; i < 50; i++)
        {
            var categoria = categorias[random.Next(categorias.Count)];
            var ubicacion = ubicaciones[random.Next(ubicaciones.Count)];
            var nombre = NombresAtractivos[i % NombresAtractivos.Length];
            var slugBase = nombre.ToLower().Replace(" ", "-").Replace("de", "de").Replace("el", "el").Replace("la", "la");
            
            var atractivo = new Atractivo
            {
                Id = Guid.NewGuid(),
                Nombre = nombre,
                Slug = slugBase + "-" + (i + 1),
                Descripcion = DescripcionesCortas[random.Next(DescripcionesCortas.Length)],
                DescripcionLarga = DescripcionesLargas[random.Next(DescripcionesLargas.Length)],
                UbicacionId = ubicacion.Id,
                CategoriaId = categoria.Id,
                PrecioAproximado = random.Next(0, 200),
                Dificultad = random.Next(0, 3) == 0 ? "Facil" : (random.Next(0, 3) == 1 ? "Moderada" : "Dificil"),
                MejorEpoca = random.Next(0, 2) == 0 ? "Todo el ano" : "Mayo a Octubre",
                EsDestacado = i < 10,
                EsActivo = true,
                Latitud = -18.15 + (random.NextDouble() * 0.1 - 0.05),
                Longitud = -63.86 + (random.NextDouble() * 0.1 - 0.05),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            atractivos.Add(atractivo);
            atractivosCreados.Add((atractivo.Id, atractivo.Nombre));
        }

        context.Atractivos.AddRange(atractivos);
        await context.SaveChangesAsync();
        logger?.LogInformation("[Seed] Creados {Count} atractivos turísticos.", atractivos.Count);

        var traducciones = new List<Traduccion>();
        
        var traduccionesEN = new Dictionary<string, string>
        {
            ["Cascada Escondida de los Valles"] = "Hidden Waterfall of the Valleys",
            ["Mirador del Condor"] = "Condor Lookout Point",
            ["Cueva del Diablo"] = "Devils Cave",
            ["Laguna Azul Andina"] = "Andean Blue Lagoon",
            ["Sendero del Puma"] = "Puma Trail",
            ["Ruinas Coloniales de Santa Cruz"] = "Colonial Ruins of Santa Cruz",
            ["Aldea Ecologica El Rodeo"] = "Ecological Village El Rodeo",
            ["Pozo Azul Natural"] = "Natural Blue Pool",
            ["Cerro de la Cruz Sagrada"] = "Hill of the Sacred Cross",
            ["Bosque Nublado de Samaipata"] = "Cloud Forest of Samaipata"
        };

        var traduccionesPT = new Dictionary<string, string>
        {
            ["Cascada Escondida de los Valles"] = "Cachoeira Escondida dos Vales",
            ["Mirador del Condor"] = "Mirante do Condor",
            ["Cueva del Diablo"] = "Caverna do Diabo",
            ["Laguna Azul Andina"] = "Lagoa Azul Andina",
            ["Sendero del Puma"] = "Trilha da Puma",
            ["Ruinas Coloniales de Santa Cruz"] = "Ruinas Coloniais de Santa Cruz",
            ["Aldea Ecologica El Rodeo"] = "Aldeia Ecologica El Rodeo",
            ["Pozo Azul Natural"] = "Poco Azul Natural",
            ["Cerro de la Cruz Sagrada"] = "Morro da Cruz Sagrada",
            ["Bosque Nublado de Samaipata"] = "Floresta Nublada de Samaipata"
        };

        foreach (var atractivo in atractivosCreados)
        {
            var nombreEN = traduccionesEN.ContainsKey(atractivo.Nombre) 
                ? traduccionesEN[atractivo.Nombre] : "Tourist Attraction " + atractivo.Nombre;
            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Nombre",
                Idioma = "en",
                Valor = nombreEN,
                CreatedAt = DateTime.UtcNow
            });

            var nombrePT = traduccionesPT.ContainsKey(atractivo.Nombre) 
                ? traduccionesPT[atractivo.Nombre] : "Atracao Turistica " + atractivo.Nombre;
            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Nombre",
                Idioma = "pt",
                Valor = nombrePT,
                CreatedAt = DateTime.UtcNow
            });

            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Descripcion",
                Idioma = "en",
                Valor = "Discover this amazing place in the heart of Samaipata. A unique experience combining natural beauty with local culture.",
                CreatedAt = DateTime.UtcNow
            });

            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Descripcion",
                Idioma = "pt",
                Valor = "Descubra este incrivel lugar no coracao de Samaipata. Uma experiencia unica combinando beleza natural com cultura local.",
                CreatedAt = DateTime.UtcNow
            });
        }

        context.Traducciones.AddRange(traducciones);
        await context.SaveChangesAsync();
        logger?.LogInformation("[Seed] Creadas {Count} traducciones.", traducciones.Count);

        var nombresTuristas = new string[] { "Carlos", "Maria", "Joao", "Ana", "Michael", "Sophie", "Lucas", "Sofia", "Diego", "Lucia" };
        var paises = new string[] { "Argentina", "Brasil", "Estados Unidos", "Francia", "Alemania", "Espana", "Chile", "Colombia", "Mexico", "Peru" };
        var comentariosEN = new string[] {
            "Amazing place! Highly recommended.", "Great experience, will come back.", 
            "Beautiful scenery and friendly locals.", "Worth every penny!", 
            "The guide was very knowledgeable.", "Perfect for families.",
            "Incredible views!", "A hidden gem.", "Must visit!",
            "Exceeded my expectations."
        };
        var comentariosPT = new string[] {
            "Lugar incrivel! Altamente recomendado.", "Otima experiencia, voltarei.",
            "Linda paisagem e locais amigaveis.", "Vale cada centavo!",
            "O guia era muito conhecedor.", "Perfeito para familias.",
            "Visuais incriveis!", "Uma joia escondida.", "Must visit!",
            "Superou minhas expectativas."
        };
        var comentariosES = new string[] {
            "Lugar incrivel! Altamente recomendado.", "Gran experiencia, volvere.",
            "Hermoso paisaje y gente amable.", "Vale cada peso!",
            "El guia era muy conocedor.", "Perfecto para familias.",
            "Vistas increibles!", "Una gema oculta.", "Must visit!",
            "Supero mis expectativas."
        };

        foreach (var atractivo in atractivosCreados)
        {
            var numResenas = random.Next(3, 8);
            for (int i = 0; i < numResenas; i++)
            {
                var pais = paises[random.Next(paises.Length)];
                var nombre = nombresTuristas[random.Next(nombresTuristas.Length)];
                var rating = random.Next(3, 6);
                var comentarioES = comentariosES[random.Next(comentariosES.Length)];
                var comentarioEN = comentariosEN[random.Next(comentariosEN.Length)];
                var comentarioPT = comentariosPT[random.Next(comentariosPT.Length)];

                traducciones.Add(new Traduccion
                {
                    TablaRelacionada = "Atractivos",
                    RegistroId = atractivo.Id,
                    Campo = "Resenna_Pais_" + pais,
                    Idioma = "es",
                    Valor = nombre + " (" + pais + "): " + comentarioES + " - " + rating + "★",
                    CreatedAt = DateTime.UtcNow
                });
                traducciones.Add(new Traduccion
                {
                    TablaRelacionada = "Atractivos",
                    RegistroId = atractivo.Id,
                    Campo = "Resenna_Pais_" + pais,
                    Idioma = "en",
                    Valor = nombre + " (" + pais + "): " + comentarioEN + " - " + rating + "★",
                    CreatedAt = DateTime.UtcNow
                });
                traducciones.Add(new Traduccion
                {
                    TablaRelacionada = "Atractivos",
                    RegistroId = atractivo.Id,
                    Campo = "Resenna_Pais_" + pais,
                    Idioma = "pt",
                    Valor = nombre + " (" + pais + "): " + comentarioPT + " - " + rating + "★",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await context.SaveChangesAsync();
        logger?.LogInformation("[Seed] Creadas reseñas simuladas.");

        logger?.LogInformation("[Seed] Seeding masivo completado exitosamente! " +
            "{Atractivos} atractivos, {Traducciones} traducciones",
            50, traducciones.Count);
    }
}