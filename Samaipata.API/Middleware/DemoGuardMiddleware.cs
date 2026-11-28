namespace Samaipata.API.Middleware;

/// <summary>
/// Public demo only (<c>DEMO_MODE=true</c>): the demo accounts are shared, so requests that would let
/// one visitor lock the others out (password changes, user management) are refused with 403.
/// Content editing stays open; the demo database is reset regularly.
/// </summary>
public class DemoGuardMiddleware
{
    private readonly RequestDelegate _next;

    public DemoGuardMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public static bool IsBlocked(string method, string path)
    {
        if (path.Equals("/api/auth/change-password", StringComparison.OrdinalIgnoreCase))
            return HttpMethods.IsPost(method);

        var isUsers = path.Equals("/api/usuarios", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/usuarios/", StringComparison.OrdinalIgnoreCase);
        return isUsers && !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsBlocked(context.Request.Method, context.Request.Path.Value ?? string.Empty))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { message = "Esta acción está deshabilitada en la demo pública." });
            return;
        }

        await _next(context);
    }
}
