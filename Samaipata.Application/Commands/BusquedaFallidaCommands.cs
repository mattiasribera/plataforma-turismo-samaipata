using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>
/// Lists failed searches, one page at a time. The handler clamps <c>Page</c> to at least 1 and <c>PageSize</c> to
/// 1..<see cref="MaxPageSize"/>. <c>Search</c> matches the term case-insensitively.
/// </summary>
public record GetBusquedasFallidasQuery(bool? Atendidas, string? Search, int Page, int PageSize)
    : IRequest<PagedResult<BusquedaFallidaDto>>
{
    /// <summary>Largest page size a caller can request.</summary>
    public const int MaxPageSize = 50;
}

/// <summary>Top <see cref="Cantidad"/> pending terms by summed count.</summary>
public record GetTopBusquedasFallidasQuery(int Cantidad) : IRequest<List<BusquedaFallidaResumenDto>>;

/// <summary>Marks a failed search as attended and overwrites its admin notes. Returns false when it does not exist.</summary>
public record MarcarBusquedaFallidaAtendidaCommand(Guid Id, string? NotasAdmin) : IRequest<bool>;
