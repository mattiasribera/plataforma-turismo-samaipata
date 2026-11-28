namespace Samaipata.Application.Interfaces;

/// <summary>Records public searches that returned results, for the admin search analytics.</summary>
public interface IBusquedaRegistroService
{
    /// <summary>
    /// Records one finished search with results, reported by the web (POST /api/buscar/log). The term is normalized like failed searches (trimmed, lowercased, bounded length). Errors are
    /// logged and swallowed.
    /// </summary>
    Task RegistrarAsync(string termino, int totalResultados);
}
