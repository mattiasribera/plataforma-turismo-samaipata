using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class GetAlertasActivasHandler : IRequestHandler<GetAlertasActivasQuery, List<AlertaReadDto>>
{
    private readonly IAlertaRepository _repo;

    public GetAlertasActivasHandler(IAlertaRepository repo) => _repo = repo;

    public async Task<List<AlertaReadDto>> Handle(GetAlertasActivasQuery request, CancellationToken ct)
    {
        var items = await _repo.GetActivasAsync();
        return items.Select(Map).ToList();
    }

    private static AlertaReadDto Map(AlertaLocal a) => new()
    {
        Id = a.Id, Titulo = a.Titulo, Descripcion = a.Descripcion,
        Tipo = a.Tipo.ToString(), TipoValor = (int)a.Tipo,
        Severidad = a.Severidad.ToString(), SeveridadValor = (int)a.Severidad,
        ZonaAfectada = a.ZonaAfectada, FechaInicio = a.FechaInicio, FechaFin = a.FechaFin,
        Activa = a.Activa, CreadaPor = a.CreadaPor, CreatedAt = a.CreatedAt
    };
}

public class GetAllAlertasHandler : IRequestHandler<GetAllAlertasQuery, List<AlertaReadDto>>
{
    private readonly IAlertaRepository _repo;

    public GetAllAlertasHandler(IAlertaRepository repo) => _repo = repo;

    public async Task<List<AlertaReadDto>> Handle(GetAllAlertasQuery request, CancellationToken ct)
    {
        var items = await _repo.GetAllAsync();
        return items.Select(Map).ToList();
    }

    private static AlertaReadDto Map(AlertaLocal a) => new()
    {
        Id = a.Id, Titulo = a.Titulo, Descripcion = a.Descripcion,
        Tipo = a.Tipo.ToString(), TipoValor = (int)a.Tipo,
        Severidad = a.Severidad.ToString(), SeveridadValor = (int)a.Severidad,
        ZonaAfectada = a.ZonaAfectada, FechaInicio = a.FechaInicio, FechaFin = a.FechaFin,
        Activa = a.Activa, CreadaPor = a.CreadaPor, CreatedAt = a.CreatedAt
    };
}

public class GetAlertaByIdHandler : IRequestHandler<GetAlertaByIdQuery, AlertaReadDto?>
{
    private readonly IAlertaRepository _repo;

    public GetAlertaByIdHandler(IAlertaRepository repo) => _repo = repo;

    public async Task<AlertaReadDto?> Handle(GetAlertaByIdQuery request, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(request.Id);
        return item == null ? null : Map(item);
    }

    private static AlertaReadDto Map(AlertaLocal a) => new()
    {
        Id = a.Id, Titulo = a.Titulo, Descripcion = a.Descripcion,
        Tipo = a.Tipo.ToString(), TipoValor = (int)a.Tipo,
        Severidad = a.Severidad.ToString(), SeveridadValor = (int)a.Severidad,
        ZonaAfectada = a.ZonaAfectada, FechaInicio = a.FechaInicio, FechaFin = a.FechaFin,
        Activa = a.Activa, CreadaPor = a.CreadaPor, CreatedAt = a.CreatedAt
    };
}

public class CreateAlertaHandler : IRequestHandler<CreateAlertaCommand, AlertaMutationResult>
{
    private readonly IAlertaRepository _repo;
    private readonly IAuditService _audit;

    public CreateAlertaHandler(IAlertaRepository repo, IAuditService audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public async Task<AlertaMutationResult> Handle(CreateAlertaCommand request, CancellationToken ct)
    {
        var alerta = new AlertaLocal
        {
            Titulo = request.Titulo.Trim(),
            Descripcion = request.Descripcion.Trim(),
            Tipo = (TipoAlerta)request.Tipo,
            Severidad = (SeveridadAlerta)request.Severidad,
            ZonaAfectada = request.ZonaAfectada?.Trim(),
            FechaInicio = DateTime.UtcNow,
            FechaFin = request.FechaFin != null
                ? DateTime.Parse(request.FechaFin, null, System.Globalization.DateTimeStyles.RoundtripKind)
                : null,
            Activa = true,
            CreadaPor = request.CreadoPor
        };

        _repo.Add(alerta);
        await _repo.SaveChangesAsync();

        await _audit.LogAsync("CREATE", "Alerta", alerta.Id, null, request);

        return new AlertaMutationResult { Success = true, Action = "created", Data = Map(alerta) };
    }

    private static AlertaReadDto Map(AlertaLocal a) => new()
    {
        Id = a.Id, Titulo = a.Titulo, Descripcion = a.Descripcion,
        Tipo = a.Tipo.ToString(), TipoValor = (int)a.Tipo,
        Severidad = a.Severidad.ToString(), SeveridadValor = (int)a.Severidad,
        ZonaAfectada = a.ZonaAfectada, FechaInicio = a.FechaInicio, FechaFin = a.FechaFin,
        Activa = a.Activa, CreadaPor = a.CreadaPor, CreatedAt = a.CreatedAt
    };
}

public class DesactivarAlertaHandler : IRequestHandler<DesactivarAlertaCommand, AlertaMutationResult>
{
    private readonly IAlertaRepository _repo;
    private readonly IAuditService _audit;

    public DesactivarAlertaHandler(IAlertaRepository repo, IAuditService audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public async Task<AlertaMutationResult> Handle(DesactivarAlertaCommand request, CancellationToken ct)
    {
        var alerta = await _repo.GetByIdAsync(request.Id);
        if (alerta == null)
            return new AlertaMutationResult { Success = false, ErrorMessage = "Alerta no encontrada" };

        var antes = new { alerta.Activa, alerta.FechaFin };
        alerta.Activa = false;
        alerta.FechaFin = DateTime.UtcNow;
        await _repo.SaveChangesAsync();

        await _audit.LogAsync("DEACTIVATE", "Alerta", request.Id, antes, new { Activa = false, FechaFin = alerta.FechaFin });

        return new AlertaMutationResult
        {
            Success = true, Action = "deactivated", DeletedId = request.Id
        };
    }
}

public class DeleteAlertaHandler : IRequestHandler<DeleteAlertaCommand, AlertaMutationResult>
{
    private readonly IAlertaRepository _repo;
    private readonly IAuditService _audit;

    public DeleteAlertaHandler(IAlertaRepository repo, IAuditService audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public async Task<AlertaMutationResult> Handle(DeleteAlertaCommand request, CancellationToken ct)
    {
        var alerta = await _repo.GetByIdAsync(request.Id);
        if (alerta == null)
            return new AlertaMutationResult { Success = false, ErrorMessage = "Alerta no encontrada" };

        await _audit.LogAsync("DELETE", "Alerta", request.Id, alerta, null);

        alerta.IsDeleted = true;
        alerta.DeletedAt = DateTime.UtcNow;
        await _repo.SaveChangesAsync();

        return new AlertaMutationResult { Success = true, Action = "deleted", DeletedId = request.Id };
    }
}

public class BroadcastAlertaHandler : IRequestHandler<BroadcastAlertaCommand, AlertaMutationResult>
{
    public Task<AlertaMutationResult> Handle(BroadcastAlertaCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var readDto = new AlertaReadDto
        {
            Id = Guid.NewGuid(),
            Titulo = dto.Titulo ?? "Alerta",
            Descripcion = dto.Mensaje,
            Tipo = dto.Severidad,
            TipoValor = dto.Severidad switch { "Critica" => 2, "Advertencia" => 1, _ => 0 },
            Severidad = dto.Severidad,
            SeveridadValor = dto.Severidad switch { "Critica" => 2, "Advertencia" => 1, _ => 0 },
            ZonaAfectada = dto.ZonaAfectada,
            FechaInicio = DateTime.UtcNow,
            Activa = true,
            CreatedAt = DateTime.UtcNow
        };

        return Task.FromResult(new AlertaMutationResult
        {
            Success = true, Action = "broadcast", Data = readDto
        });
    }
}
