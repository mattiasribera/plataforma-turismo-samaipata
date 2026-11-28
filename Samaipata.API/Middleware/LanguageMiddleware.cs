namespace Samaipata.API.Middleware;

public class LanguageMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly string[] SupportedLanguages = { "es", "en", "pt" };

    public LanguageMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var acceptLanguage = context.Request.Headers.AcceptLanguage.ToString();
        
        if (!string.IsNullOrEmpty(acceptLanguage))
        {
            var language = ParseLanguage(acceptLanguage);
            if (language != null)
            {
                context.Items["RequestedLanguage"] = language;
            }
        }

        await _next(context);
    }

    private static string? ParseLanguage(string acceptLanguage)
    {
        var parts = acceptLanguage.Split(',');
        foreach (var part in parts)
        {
            var lang = part.Split(';')[0].Trim().ToLower();
            
            if (lang.StartsWith("es")) return "es";
            if (lang.StartsWith("en")) return "en";
            if (lang.StartsWith("pt")) return "pt";
        }

        return null;
    }
}

public static class LanguageMiddlewareExtensions
{
    public static IApplicationBuilder UseLanguageMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<LanguageMiddleware>();
    }
}