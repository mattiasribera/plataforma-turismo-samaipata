namespace Samaipata.Application.Interfaces;

/// <summary>Records searches that returned no results, for content-gap analysis.</summary>
public interface IBusquedaFallidaService
{
    /// <summary>
    /// Records a finished search without results, reported by the web (POST /api/buscar/log). The term is trimmed and lowercased; an existing term only gets its <c>Conteo</c> incremented.
    /// Errors are logged and swallowed.
    /// </summary>
    Task RegistrarBusquedaAsync(string termino, string? sessionId = null);
}
