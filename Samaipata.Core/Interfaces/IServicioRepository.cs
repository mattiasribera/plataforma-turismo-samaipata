using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

/// <summary>
/// Filters, sort and page of the public Servicios list (GET /api/servicios). Destacados always come first; then
/// <c>SortBy</c> is matched case-insensitively against "nombre" and "precio" (honoring the direction); any other
/// value sorts by name ascending. <c>IncludeInactive</c> also lists inactive servicios (never deleted ones).
/// </summary>
public record ServicioListCriteria(
    int Page,
    int PageSize,
    string SortBy,
    bool IsDescending,
    string? Search,
    bool? Destacados,
    string? Categoria,
    string? Subcategoria,
    bool IncludeInactive = false);

public interface IServicioRepository : IRepository<Servicio>
{
    Task<Servicio?> GetBySlugAsync(string slug);
    Task<Servicio?> GetByIdWithIncludesAsync(Guid id);
    Task<IEnumerable<Servicio>> GetAllWithIncludesAsync();
    Task<IEnumerable<Servicio>> SearchAsync(string query, Guid? categoriaId = null);
    Task<IEnumerable<Servicio>> GetByCategoriaAsync(Guid categoriaId);

    /// <summary>
    /// Active (or also inactive with <see cref="ServicioListCriteria.IncludeInactive"/>), not deleted
    /// (<c>DeletedAt</c> null) servicios with ubicacion, categoria and images, filtered
    /// (search uses PostgreSQL ILIKE on name/description), counted before paging, sorted destacados first and paged.
    /// Untracked.
    /// </summary>
    Task<(List<Servicio> Items, int TotalCount)> GetActivePagedAsync(ServicioListCriteria criteria);

    /// <summary>Active, not deleted servicio by slug (case-insensitive) with its details. Untracked.</summary>
    Task<Servicio?> GetActiveBySlugWithDetailsAsync(string slug);

    /// <summary>
    /// Active, not deleted (<c>DeletedAt</c> null) servicio by id with its details; with
    /// <paramref name="includeInactive"/> an inactive, not deleted one is returned too. Untracked.
    /// </summary>
    Task<Servicio?> GetActiveByIdWithDetailsAsync(Guid id, bool includeInactive = false);

    /// <summary>Servicio by id, tracked, with its images loaded (for delete cascades).</summary>
    Task<Servicio?> GetWithImagenesForUpdateAsync(Guid id);

    /// <summary>Soft-deleted servicios with their details, ignoring query filters. Untracked.</summary>
    Task<List<Servicio>> GetSoftDeletedWithDetailsAsync();

    /// <summary>Soft-deleted servicio by id, ignoring query filters, tracked.</summary>
    Task<Servicio?> GetSoftDeletedForUpdateAsync(Guid id);

    /// <summary>
    /// Active, not deleted (neither soft-deleted nor <c>DeletedAt</c> set) servicios of the same categoria except
    /// <paramref name="excludedId"/>, with details. Untracked.
    /// </summary>
    Task<List<Servicio>> GetRelatedCandidatesAsync(Guid excludedId, Guid? categoriaId);

    /// <summary>Images (not soft-deleted) of a servicio, tracked.</summary>
    Task<List<ServicioImagen>> GetImagenesForUpdateAsync(Guid servicioId);

    /// <summary>Images of a servicio whose ids are in <paramref name="imageIds"/>, tracked.</summary>
    Task<List<ServicioImagen>> GetImagenesForUpdateAsync(Guid servicioId, IReadOnlyCollection<Guid> imageIds);

    /// <summary>
    /// Soft-deleted images of a servicio deleted at or after <paramref name="deletedSince"/>, ignoring query filters,
    /// tracked.
    /// </summary>
    Task<List<ServicioImagen>> GetImagenesDeletedSinceForUpdateAsync(Guid servicioId, DateTime deletedSince);

    /// <summary>Marks images for removal (soft-deleted on save).</summary>
    void RemoveImagenes(IEnumerable<ServicioImagen> imagenes);

    /// <summary>Adds an image row.</summary>
    void AddImagen(ServicioImagen imagen);
}
