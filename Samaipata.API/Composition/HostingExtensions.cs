using DotNetEnv;

namespace Samaipata.API.Composition;

/// <summary>
/// Process-level and host-level setup: environment file loading, external configuration mapping,
/// Kestrel limits and the local uploads folder.
/// </summary>
public static class HostingExtensions
{
    /// <summary>
    /// Loads <c>Properties/.env</c> into the process environment. Must run before the
    /// <see cref="WebApplicationBuilder"/> is created so its configuration sees the variables.
    /// </summary>
    public static void LoadSamaipataEnv()
    {
        var envPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Properties", ".env");
        if (File.Exists(envPath)) {
            Env.Load(envPath);
        } else {
            var altPath = Path.Combine(Directory.GetCurrentDirectory(), "Properties", ".env");
            if (File.Exists(altPath)) {
                Env.Load(altPath);
            }
        }
    }

    /// <summary>
    /// Maps Cloudinary environment variables into configuration, sets the Kestrel request body limit
    /// and makes sure the local uploads folder exists.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataHosting(this WebApplicationBuilder builder)
    {
        // Map Cloudinary environment variables to configuration
        var cloudName = Environment.GetEnvironmentVariable("CLOUDINARY_CLOUD_NAME");
        var apiKey = Environment.GetEnvironmentVariable("CLOUDINARY_API_KEY");
        var apiSecret = Environment.GetEnvironmentVariable("CLOUDINARY_API_SECRET");

        if (!string.IsNullOrEmpty(cloudName))
        {
            builder.Configuration["Cloudinary:CloudName"] = cloudName;
        }
        if (!string.IsNullOrEmpty(apiKey))
        {
            builder.Configuration["Cloudinary:ApiKey"] = apiKey;
        }
        if (!string.IsNullOrEmpty(apiSecret))
        {
            builder.Configuration["Cloudinary:ApiSecret"] = apiSecret;
        }

        // Configurar límite de tamaño de requests (10MB para uploads de imágenes)
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = 10_000_000; // 10 MB
        });

        // Asegurar que exista la carpeta de uploads
        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsPath))
        {
            Directory.CreateDirectory(uploadsPath);
        }

        return builder;
    }

    /// <summary>
    /// Registers MVC controllers with the API JSON conventions and the HTTP context accessor.
    /// API-side validators (e.g. ServicioValidator) come from the assembly scan in AddSamaipataApplication.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataControllers(this WebApplicationBuilder builder)
    {
        builder.Services.AddControllers()
            .AddJsonOptions(options => {
                options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

            });

        builder.Services.AddHttpContextAccessor();

        return builder;
    }
}
