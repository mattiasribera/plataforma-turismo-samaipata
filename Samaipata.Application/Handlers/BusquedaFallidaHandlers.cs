using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the BusquedaFallida vertical.</summary>
public static class BusquedaFallidaMapping
{
    public static BusquedaFallidaDto ToDto(BusquedaFallida b) => new()
    {
        Id = b.Id,
        Termino = b.Termino,
        SessionId = b.SessionId,
        Conteo = b.Conteo,
        Atendida = b.Atendida,
        FechaAtencion = b.FechaAtencion,
        NotasAdmin = b.NotasAdmin,
        CreatedAt = b.CreatedAt
    };

    public static BusquedaFallidaResumenDto ToResumen(BusquedaFallidaTotal t) => new()
    {
        Termino = t.Termino,
        ConteoTotal = t.ConteoTotal,
        PrimeraBusqueda = t.PrimeraBusqueda,
        UltimaBusqueda = t.UltimaBusqueda,
        Atendida = false
    };
}

public class GetBusquedasFallidasHandler : IRequestHandler<GetBusquedasFallidasQuery, PagedResult<BusquedaFallidaDto>>
{
    private readonly IUnitOfWork _uow;

    public GetBusquedasFallidasHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<BusquedaFallidaDto>> Handle(GetBusquedasFallidasQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, GetBusquedasFallidasQuery.MaxPageSize);

        var (items, total) = await _uow.BusquedasFallidas.GetPagedAsync(
            request.Atendidas, request.Search, page, pageSize);

        return new PagedResult<BusquedaFallidaDto>(
            items.Select(BusquedaFallidaMapping.ToDto).ToList(), total, page, pageSize);
    }
}

public class GetTopBusquedasFallidasHandler : IRequestHandler<GetTopBusquedasFallidasQuery, List<BusquedaFallidaResumenDto>>
{
    private readonly IUnitOfWork _uow;

    public GetTopBusquedasFallidasHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<BusquedaFallidaResumenDto>> Handle(GetTopBusquedasFallidasQuery request, CancellationToken ct)
    {
        var totals = await _uow.BusquedasFallidas.GetTopPendingAsync(request.Cantidad);
        return totals.Select(BusquedaFallidaMapping.ToResumen).ToList();
    }
}

public class MarcarBusquedaFallidaAtendidaHandler : IRequestHandler<MarcarBusquedaFallidaAtendidaCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public MarcarBusquedaFallidaAtendidaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(MarcarBusquedaFallidaAtendidaCommand request, CancellationToken ct)
    {
        var busqueda = await _uow.BusquedasFallidas.GetByIdAsync(request.Id);
        if (busqueda == null) return false;

        busqueda.Atendida = true;
        busqueda.FechaAtencion = DateTime.UtcNow;
        busqueda.NotasAdmin = request.NotasAdmin;
        busqueda.UpdatedAt = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
