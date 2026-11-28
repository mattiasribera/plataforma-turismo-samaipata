using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Samaipata.API.Composition;

/// <summary>JWT bearer authentication and the RBAC authorization policies.</summary>
public static class AuthExtensions
{
    /// <summary>
    /// Validates the JWT signing key (fail fast outside Development/Testing), registers JWT bearer
    /// authentication (token from the Authorization header or the <c>jwt</c> cookie) and the role policies.
    /// </summary>
    /// <exception cref="InvalidOperationException">The signing key is missing or weak for the environment.</exception>
    public static WebApplicationBuilder AddSamaipataAuth(this WebApplicationBuilder builder)
    {
        // JWT Authentication — fail fast on a missing or weak signing key outside Development/Testing.
        var jwtSigningKey = Samaipata.API.Security.JwtKeyValidator.EnsureValid(
            builder.Configuration["Jwt:Key"], builder.Environment.EnvironmentName);

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => {
                options.TokenValidationParameters = new TokenValidationParameters {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey))
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue("jwt", out var token))
                        {
                            context.Token = token;
                        }
                        return Task.CompletedTask;
                    }
                };
            });

        // RBAC Authorization Policies
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("ViewerOrAbove", policy =>
                policy.RequireRole("Viewer", "Editor", "SuperAdmin", "Moderador", "JefeTransito"));

            options.AddPolicy("ModeradorOrAbove", policy =>
                policy.RequireRole("Moderador", "Editor", "SuperAdmin", "JefeTransito"));

            options.AddPolicy("EditorOrAbove", policy =>
                policy.RequireRole("Editor", "SuperAdmin", "JefeTransito"));

            options.AddPolicy("SuperAdminOnly", policy =>
                policy.RequireRole("SuperAdmin"));

            // Policy para override de carretera: Solo SuperAdmin y JefeTransito pueden hacer overrides
            options.AddPolicy("RoadAdmin", policy =>
                policy.RequireRole("SuperAdmin", "JefeTransito"));
        });

        return builder;
    }

    /// <summary>
    /// Fails startup if the dev auth bypass flag leaked into a non-Development deployment.
    /// </summary>
    /// <exception cref="InvalidOperationException">The bypass flag is set outside Development.</exception>
    public static WebApplicationBuilder EnsureSamaipataDevAuthBypassAllowed(this WebApplicationBuilder builder)
    {
        // Fail fast if the dev auth bypass flag leaked into a non-Development deployment.
        Samaipata.API.Security.DevAuthBypass.EnsureAllowed(
            builder.Environment.EnvironmentName, builder.Configuration[Samaipata.API.Security.DevAuthBypass.FlagName]);

        return builder;
    }
}
