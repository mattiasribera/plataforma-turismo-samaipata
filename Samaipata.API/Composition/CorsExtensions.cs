namespace Samaipata.API.Composition;

/// <summary>The <c>SamaipataTurismoPolicy</c> CORS policy.</summary>
public static class CorsExtensions
{
    /// <summary>CORS policy name used by the pipeline.</summary>
    public const string PolicyName = "SamaipataTurismoPolicy";

    /// <summary>
    /// Registers the CORS policy: any origin in Development, otherwise only <c>ALLOWED_ORIGINS</c>
    /// (comma separated), which is mandatory outside Development.
    /// </summary>
    /// <exception cref="InvalidOperationException">ALLOWED_ORIGINS is missing outside Development.</exception>
    public static WebApplicationBuilder AddSamaipataCors(this WebApplicationBuilder builder)
    {
        // CORS — Política segura para producción
        // En producción: usar ALLOWED_ORIGINS desde variables de entorno
        // Formato: "https://example.com,https://sub.example.com"
        var allowedOriginsConfig = builder.Configuration["ALLOWED_ORIGINS"];
        // Without ALLOWED_ORIGINS only Development can start, and Development allows any origin below.
        var allowedOrigins = !string.IsNullOrEmpty(allowedOriginsConfig)
            ? allowedOriginsConfig.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(o => o.Trim()).ToArray()
            : Array.Empty<string>();

        // En producción, verificar que Origins estén configurados correctamente
        if (!builder.Environment.IsDevelopment() && string.IsNullOrEmpty(allowedOriginsConfig))
        {
            throw new InvalidOperationException(
                "ALLOWED_ORIGINS debe estar configurado en producción. " +
                "Configure la variable de entorno ALLOWED_ORIGINS con los dominios separados por coma.");
        }

        builder.Services.AddCors(options => {
            options.AddPolicy(PolicyName, policy =>
            {
                if (builder.Environment.IsDevelopment())
                {
                    // En desarrollo: permitir cualquier origen
                    policy
                        .SetIsOriginAllowed(_ => true)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                }
                else
                {
                    // En producción: usar orígenes configurados
                    policy
                        .WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                }
            });
        });

        return builder;
    }
}
