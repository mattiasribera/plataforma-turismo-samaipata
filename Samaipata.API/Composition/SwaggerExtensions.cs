using Microsoft.OpenApi.Models;

namespace Samaipata.API.Composition;

/// <summary>OpenAPI document generation.</summary>
public static class SwaggerExtensions
{
    /// <summary>Registers the endpoints API explorer and the Swagger generator with the Bearer security scheme.</summary>
    public static WebApplicationBuilder AddSamaipataSwagger(this WebApplicationBuilder builder)
    {
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c => {
            c.SwaggerDoc("v1", new OpenApiInfo {
                Title = "Samaipata Turismo API",
                Version = "v1",
                Description = "API REST del portal turístico de Samaipata, Bolivia",
                Contact = new OpenApiContact {
                    Name = "Samaipata Turismo",
                    Url = new Uri("https://github.com/mattiasribera")
                }
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Ingrese 'Bearer' [espacio] y su token.\nEjemplo: 'Bearer 12345abcdef'"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new string[] {}
                }
            });

            c.EnableAnnotations();
        });

        return builder;
    }
}
