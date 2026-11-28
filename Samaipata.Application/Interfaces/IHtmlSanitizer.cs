namespace Samaipata.Application.Interfaces;

/// <summary>Removes unsafe markup from user-provided HTML (Ganss.Xss defaults).</summary>
public interface IHtmlSanitizer
{
    string Sanitize(string html);
}
