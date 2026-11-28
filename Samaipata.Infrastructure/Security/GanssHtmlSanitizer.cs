using Ganss.Xss;

namespace Samaipata.Infrastructure.Security;

/// <summary>
/// <see cref="Samaipata.Application.Interfaces.IHtmlSanitizer"/> over the Ganss.Xss <see cref="HtmlSanitizer"/> singleton (default rules).
/// </summary>
public sealed class GanssHtmlSanitizer : Samaipata.Application.Interfaces.IHtmlSanitizer
{
    private readonly HtmlSanitizer _sanitizer;

    public GanssHtmlSanitizer(HtmlSanitizer sanitizer) => _sanitizer = sanitizer;

    public string Sanitize(string html) => _sanitizer.Sanitize(html);
}
