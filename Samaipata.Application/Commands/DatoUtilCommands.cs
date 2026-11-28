using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>
/// Lists entries, one page at a time: active ones only, or every entry when <paramref name="IncludeInactive"/>
/// (admin callers). Paging values are used as received (the API binding model caps <c>PageSize</c> at 50).
/// </summary>
public record GetDatosUtilesQuery(int Page, int PageSize, string SortBy, bool Descending, string? Search, string? Categoria,
    bool IncludeInactive = false)
    : IRequest<PagedResult<DatoUtilReadDto>>;

/// <summary>Lists the distinct categorias of the active entries.</summary>
public record GetDatoUtilCategoriasQuery : IRequest<List<string>>;

/// <summary>
/// Returns one entry by id, or null when it does not exist or is inactive and <paramref name="IncludeInactive"/>
/// is false (public callers).
/// </summary>
public record GetDatoUtilByIdQuery(Guid Id, bool IncludeInactive = false) : IRequest<DatoUtilReadDto?>;

/// <summary>Writable fields of an entry, shared by create and update.</summary>
public record DatoUtilFields(
    string Categoria,
    string Titulo,
    string? Descripcion,
    string? Valor,
    string? Icono,
    string? Telefono,
    double? Latitud,
    double? Longitud,
    int OrdenDisplay,
    bool EsActivo,
    bool EsEmergencia);

/// <summary>Creates an entry; invalidates the emergency contacts cache when it is an emergency entry.</summary>
public record CreateDatoUtilCommand(DatoUtilFields Fields) : IRequest<DatoUtilReadDto>;

/// <summary>
/// Overwrites an entry (active or not, so it can be reactivated) with the sent fields. Returns false when it does
/// not exist. Invalidates the emergency contacts cache when the entry was or is an emergency entry.
/// </summary>
public record UpdateDatoUtilCommand(Guid Id, DatoUtilFields Fields) : IRequest<bool>;

/// <summary>
/// Deactivates an entry (<c>EsActivo = false</c>; it is not soft-deleted) and invalidates the emergency
/// contacts cache. Returns false when it does not exist or is already inactive.
/// </summary>
public record DeleteDatoUtilCommand(Guid Id) : IRequest<bool>;

/// <summary>Active emergency entries grouped by categoria; cached in process for 60 minutes.</summary>
public record GetContactosEmergenciaQuery : IRequest<EmergenciaResponseDto>;
