using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the Auditoria vertical. Null text fields read as "-" (or "Sistema").</summary>
public static class AuditoriaMapping
{
    public static LogActividadDto ToActividad(AuditLog l) => new()
    {
        Id = l.Id,
        UsuarioId = l.UsuarioId,
        EmailUsuario = l.Email ?? "-",
        NombreUsuario = l.Email ?? "Sistema",
        Accion = l.Accion,
        Entidad = l.Entidad,
        EntidadId = l.EntidadId,
        DatosAnterioresJson = l.DetallesAntes,
        DatosNuevosJson = l.DetallesDespues,
        Fecha = l.Fecha
    };

    public static LogAccesoDto ToAcceso(AuditLog l) => new()
    {
        Id = l.Id,
        UsuarioId = l.UsuarioId,
        EmailIntentado = l.EmailIntentado ?? "-",
        DireccionIp = l.DireccionIp ?? "-",
        Navegador = l.Navegador ?? "-",
        Resultado = l.Resultado!,
        MensajeError = l.MensajeError,
        Fecha = l.Fecha
    };

    public static int TotalPages(int totalCount, int pageSize) => (int)Math.Ceiling(totalCount / (double)pageSize);

    /// <summary>Page raised to at least 1 and page size clamped to 1..<see cref="GetAuditoriaActividadQuery.MaxPageSize"/>.</summary>
    public static (int Page, int PageSize) ClampPaging(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, GetAuditoriaActividadQuery.MaxPageSize));
}

public class GetAuditoriaActividadHandler : IRequestHandler<GetAuditoriaActividadQuery, AuditoriaResponse>
{
    private readonly IUnitOfWork _uow;

    public GetAuditoriaActividadHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AuditoriaResponse> Handle(GetAuditoriaActividadQuery request, CancellationToken ct)
    {
        var (page, pageSize) = AuditoriaMapping.ClampPaging(request.Page, request.PageSize);
        var (items, total) = await _uow.AuditLogs.GetActividadPagedAsync(
            request.UsuarioEmail, request.Accion, request.Entidad, page, pageSize);

        return new AuditoriaResponse
        {
            Items = items.Select(AuditoriaMapping.ToActividad).ToList(),
            TotalCount = total,
            PageSize = pageSize,
            CurrentPage = page,
            TotalPages = AuditoriaMapping.TotalPages(total, pageSize)
        };
    }
}

public class GetAuditoriaAccesosHandler : IRequestHandler<GetAuditoriaAccesosQuery, AccesosResponse>
{
    private readonly IUnitOfWork _uow;

    public GetAuditoriaAccesosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AccesosResponse> Handle(GetAuditoriaAccesosQuery request, CancellationToken ct)
    {
        var (page, pageSize) = AuditoriaMapping.ClampPaging(request.Page, request.PageSize);
        var (items, total) = await _uow.AuditLogs.GetAccesosPagedAsync(
            request.Email, request.SoloFallidos == true, request.SoloExitos == true, page, pageSize);

        return new AccesosResponse
        {
            Items = items.Select(AuditoriaMapping.ToAcceso).ToList(),
            TotalCount = total,
            PageSize = pageSize,
            CurrentPage = page,
            TotalPages = AuditoriaMapping.TotalPages(total, pageSize)
        };
    }
}
