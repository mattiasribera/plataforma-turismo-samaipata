using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>Persistence port for useful data entries (phone numbers, emergency contacts, tips).</summary>
public interface IDatoUtilRepository : IRepository<DatoUtil>
{
    /// <summary>
    /// Returns one page of active entries, or of every entry when <paramref name="includeInactive"/>.
    /// <paramref name="categoria"/> is an exact match; <paramref name="search"/>
    /// is a case-insensitive match over titulo and descripcion. <paramref name="sortBy"/> accepts
    /// <c>categoria</c>, <c>titulo</c> or <c>orden</c> (case-insensitive); anything else sorts by orden then titulo.
    /// </summary>
    /// <returns>The page items and the total number of matching entries.</returns>
    Task<(List<DatoUtil> Items, int TotalCount)> GetActivePagedAsync(
        string? categoria, string? search, string sortBy, bool descending, int page, int pageSize,
        bool includeInactive = false);

    /// <summary>Returns the distinct categorias of the active entries.</summary>
    Task<List<string>> GetActiveCategoriasAsync();

    /// <summary>Returns the active emergency entries ordered by orden then titulo (read-only).</summary>
    Task<List<DatoUtil>> GetActiveEmergencyContactsAsync();
}
