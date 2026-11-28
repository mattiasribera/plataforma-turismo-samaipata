using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>
/// Paged list of active servicios, or of active and inactive ones when <c>IncludeInactive</c> (EditorOrAbove
/// callers); deleted servicios (soft-deleted or <c>DeletedAt</c> set) are never listed. Destacados always come
/// first, then <c>SortBy</c> "nombre" or "precio" (case-insensitive, honoring <c>IsDescending</c>); any other value
/// sorts by name ascending. <c>Search</c> matches name or description with ILIKE (<c>%</c> and <c>_</c> match
/// literally). A <c>Page</c> below 1 is treated as the first page.
/// </summary>
public record GetServiciosQuery(
    int Page,
    int PageSize,
    string SortBy,
    bool IsDescending,
    string? Search,
    bool? Destacados,
    string? Categoria,
    string? Subcategoria,
    bool IncludeInactive = false) : IRequest<PagedResult<ServicioReadDto>>;

/// <summary>Active, not deleted servicio by slug (case-insensitive). Null when not found.</summary>
public record GetServicioBySlugQuery(string Slug) : IRequest<ServicioReadDto?>;

/// <summary>
/// Active, not deleted (DeletedAt null) servicio by id. Null when not found. <c>IncludeInactive</c> also returns
/// an inactive, not deleted servicio (EditorOrAbove reads and the answer to a create).
/// </summary>
public record GetServicioByIdQuery(Guid Id, bool IncludeInactive = false) : IRequest<ServicioReadDto?>;

/// <summary>
/// Related servicios of the same categoria. With <c>RadioKm</c> and a base with coordinates: within the radius,
/// nearest first. Otherwise a random sample. Only active, not deleted servicios. Up to <c>Take</c> items; empty when
/// the base is not readable by id (unknown, inactive or deleted).
/// </summary>
public record GetServiciosRelacionadosQuery(Guid Id, int Take, double? RadioKm) : IRequest<List<ServicioReadDto>>;

/// <summary>Soft-deleted servicios (admin recycle bin).</summary>
public record GetServiciosEliminadosQuery : IRequest<List<ServicioReadDto>>;

/// <summary>Image sent with a servicio write. An empty id gets a new one.</summary>
public record ServicioImagenInput(Guid Id, string Url, string? PublicId, int Orden, bool EsPrincipal);

/// <summary>Fields shared by the create and update commands (validated by the servicio command validators).</summary>
public abstract record ServicioWriteFields
{
    public string Nombre { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? Subcategoria { get; init; }
    public IReadOnlyList<ServicioImagenInput>? Imagenes { get; init; }
    public decimal? PrecioDesde { get; init; }
    public decimal? PrecioHasta { get; init; }
    public string? HorarioAtencion { get; init; }
    public bool EsActivo { get; init; } = true;
    public bool EsDestacado { get; init; }
    public string? WhatsApp { get; init; }
    public string? Telefono { get; init; }
    public string? Direccion { get; init; }
    public double? Latitud { get; init; }
    public double? Longitud { get; init; }
    public Guid? UbicacionId { get; init; }
    public Guid? CategoriaId { get; init; }
}

/// <summary>
/// Creates a servicio and returns its id. Throws <see cref="InvalidOperationException"/> when an active destacado
/// would exceed the destacados limit (only active, not deleted destacados count) (the controller answers it as a 400 ApiError, like any other InvalidOperationException).
/// </summary>
public record CreateServicioCommand : ServicioWriteFields, IRequest<Guid>;

/// <summary>
/// Replaces a servicio's fields and images. Sent images whose id is one of the servicio's current images are kept
/// and updated (a replaced public id is deleted from Cloudinary); the others are added; current images that are not
/// sent are deleted from Cloudinary and soft-deleted. False when it does not exist. Throws
/// <see cref="InvalidOperationException"/> when becoming an active destacado would exceed the limit.
/// </summary>
public record UpdateServicioCommand(Guid Id) : ServicioWriteFields, IRequest<bool>;

/// <summary>Soft-deletes a servicio and its images, keeping their Cloudinary assets for a restore. False when not found.</summary>
public record DeleteServicioCommand(Guid Id) : IRequest<bool>;

/// <summary>
/// Restores a soft-deleted servicio and the images deleted with it (DeletedAt at or after the servicio's); images
/// removed earlier stay deleted. False when it is not soft-deleted.
/// </summary>
public record RestoreServicioCommand(Guid Id) : IRequest<bool>;

/// <summary>New position of one image.</summary>
public record ServicioImagenOrden(Guid Id, int Orden);

/// <summary>
/// Updates image positions of a servicio. False, changing nothing, when the servicio does not exist or any id is not
/// one of its images.
/// </summary>
public record ReorderServicioImagenesCommand(Guid ServicioId, IReadOnlyList<ServicioImagenOrden> Orden) : IRequest<bool>;
