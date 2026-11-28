using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Primitives;
using Samaipata.API.Security;

namespace Samaipata.API.Middleware;

/// <summary>
/// Injects SuperAdmin claims into requests without a Bearer token so the local Admin
/// can be used without logging in. Active only when <see cref="DevAuthBypass.IsEnabled"/>
/// holds (Development AND DEV_AUTH_BYPASS=true); Program.cs registers it under the same rule.
/// </summary>
public class DevAuthBypassMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _enabled;

    public DevAuthBypassMiddleware(RequestDelegate next, IWebHostEnvironment env, IConfiguration configuration)
    {
        _next = next;
        // Defense in depth: re-check the opt-in rule even though registration is already gated.
        _enabled = DevAuthBypass.IsEnabled(env.EnvironmentName, configuration[DevAuthBypass.FlagName]);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_enabled)
        {
            await _next(context);
            return;
        }

        // Si ya tiene un Authorization header válido, dejar pasar normalmente
        if (context.Request.Headers.TryGetValue("Authorization", out var authHeader)
            && authHeader.Any(v => v?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true))
        {
            await _next(context);
            return;
        }

        // Si la ruta es pública (health, GETs de lectura), dejar pasar
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        if (path.StartsWith("/api/health") ||
            path.StartsWith("/api/atractivos") && context.Request.Method == "GET" ||
            path.StartsWith("/api/servicios") && context.Request.Method == "GET" ||
            path.StartsWith("/api/clima") ||
            path.StartsWith("/api/carretera") && context.Request.Method == "GET")
        {
            await _next(context);
            return;
        }

        // Para endpoints protegidos sin token en desarrollo:
        // Inyectar un usuario SuperAdmin fake
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "dev-admin"),
            new(ClaimTypes.NameIdentifier, "dev-admin-local"),
            new(ClaimTypes.Role, "SuperAdmin"),
            new(ClaimTypes.Role, "Editor"),
            new(ClaimTypes.Role, "Viewer"),
            new("jwt_debug_mode", "true")
        };

        var identity = new ClaimsIdentity(claims, "DevAuthBypass");
        var principal = new ClaimsPrincipal(identity);

        context.User = principal;

        // También registrar que usamos el bypass (para debugging)
        context.Items["DevAuthBypass"] = true;

        await _next(context);
    }
}
