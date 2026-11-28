using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>Persistence port for contact form submissions.</summary>
public interface IContactoRepository : IRepository<Contacto>
{
    /// <summary>
    /// Returns one page of non-deleted contacts, newest first, optionally filtered by a case-insensitive
    /// search over nombre, email and telefono.
    /// </summary>
    /// <param name="search">Optional search term; blank means no filter.</param>
    /// <param name="page">1-based page number (already clamped by the caller).</param>
    /// <param name="pageSize">Page size (already clamped by the caller).</param>
    /// <returns>The page items and the total number of matching contacts.</returns>
    Task<(List<Contacto> Items, int TotalCount)> GetPagedAsync(string? search, int page, int pageSize);
}
