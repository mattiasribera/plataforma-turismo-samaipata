using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;

namespace Samaipata.API.Composition;

/// <summary>The HTTP middleware pipeline and endpoint mapping. Middleware order is significant.</summary>
public static class PipelineExtensions
{
    /// <summary>
    /// Registers the forwarded-headers and exception-handler middleware, the first two of the pipeline.
    /// </summary>
    public static WebApplication UseSamaipataEdge(this WebApplication app)
    {
        // Forwarded Headers — Cloudflare SSL termination
        // Cloudflared termina TLS y reenvía tráfico HTTP a localhost
        // Solo confiar en proxy local (cloudflared)
        var forwardedHeadersOptions = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        };
        forwardedHeadersOptions.KnownProxies.Clear();
        forwardedHeadersOptions.KnownProxies.Add(IPAddress.Parse("127.0.0.1"));
        forwardedHeadersOptions.KnownNetworks.Clear();
        app.UseForwardedHeaders(forwardedHeadersOptions);

        app.UseExceptionHandler();

        return app;
    }

    /// <summary>
    /// Registers the rest of the pipeline, in order: Swagger (Development), static files, security headers,
    /// language, routing, CORS, uploads static files, rate limiter, dev auth bypass (opt-in), authentication
    /// and authorization.
    /// </summary>
    public static WebApplication UseSamaipataPipeline(this WebApplication app)
    {
        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment()) {
            app.UseSwagger();
            app.UseSwaggerUI(c => {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Samaipata Turismo API V1");
                c.RoutePrefix = "swagger";
            });
        }

        // Archivos estáticos base
        app.UseStaticFiles();

        // Security Headers Middleware
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            context.Response.Headers["X-XSS-Protection"] = "1; mode=block";

            await next();
        });

        if (Samaipata.Infrastructure.DatabaseSeeder.IsDemoMode(app.Configuration["DEMO_MODE"]))
            app.UseMiddleware<Samaipata.API.Middleware.DemoGuardMiddleware>();

        app.UseMiddleware<Samaipata.API.Middleware.LanguageMiddleware>();
        app.UseRouting();
        app.UseCors(CorsExtensions.PolicyName);

        // A fresh container has no upload folders yet, and PhysicalFileProvider throws on a missing root.
        Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "thumbs"));

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads")),
            RequestPath = "/uploads",
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
                ctx.Context.Response.Headers.Append("Cache-Control", "public, max-age=86400");
            }
        });

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "thumbs")),
            RequestPath = "/uploads/thumbs",
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
                ctx.Context.Response.Headers.Append("Cache-Control", "public, max-age=86400");
            }
        });

        app.UseRateLimiter();

        // Dev auth bypass: opt-in, local development only (Development AND DEV_AUTH_BYPASS=true).
        // It grants SuperAdmin to anonymous requests, so it must never run in a deployed environment.
        if (Samaipata.API.Security.DevAuthBypass.IsEnabled(
                app.Environment.EnvironmentName, app.Configuration[Samaipata.API.Security.DevAuthBypass.FlagName]))
        {
            app.Logger.LogWarning(
                "DEV AUTH BYPASS ENABLED: anonymous requests to protected endpoints run as SuperAdmin. " +
                "Local development only; unset {Flag} to disable.", Samaipata.API.Security.DevAuthBypass.FlagName);
            app.UseMiddleware<Samaipata.API.Middleware.DevAuthBypassMiddleware>();
        }

        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    /// <summary>Maps <c>/api/health</c>, the controllers and the SuperAdmin-only Prometheus scrape endpoint.</summary>
    public static WebApplication MapSamaipataEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/api/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            // Anonymous (docker healthchecks, Admin HealthDashboard): names, statuses and durations only;
            // descriptions, data and exception text only in Development. Status codes stay the default (503 when Unhealthy).
            ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(
                Samaipata.API.Security.PublicHealthResponse.Create(report, includeDetails: app.Environment.IsDevelopment()))
        });

        app.MapControllers();

        // ── Prometheus Metrics Endpoint ───────────────────────────
        // Runtime and request metrics reveal internals: SuperAdmin only (the local dev scrape works via the dev auth bypass).
        app.MapPrometheusScrapingEndpoint().RequireAuthorization("SuperAdminOnly");

        return app;
    }
}
