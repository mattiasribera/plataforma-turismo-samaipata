using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>Persistence port for failed searches (admin read side).</summary>
public interface IBusquedaFallidaRepository : IRepository<BusquedaFallida>
{
    /// <summary>
    /// Returns one page ordered by <c>Conteo</c> desc then <c>CreatedAt</c> desc. <paramref name="search"/> is
    /// matched case-insensitively as a substring of the stored term.
    /// </summary>
    /// <returns>The page items and the total number of matching rows.</returns>
    Task<(List<BusquedaFallida> Items, int TotalCount)> GetPagedAsync(bool? atendidas, string? search, int page, int pageSize);

    /// <summary>
    /// Groups the pending (not attended) rows by term and returns the <paramref name="cantidad"/> terms with the
    /// highest summed <c>Conteo</c>.
    /// </summary>
    Task<List<BusquedaFallidaTotal>> GetTopPendingAsync(int cantidad);
}

/// <summary>Aggregated failed-search counts for one term.</summary>
public record BusquedaFallidaTotal(string Termino, int ConteoTotal, DateTime PrimeraBusqueda, DateTime UltimaBusqueda);
