using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class GetIncidentesHandler : IRequestHandler<GetIncidentesQuery, List<IncidenteDto>>
{
    private readonly IIncidenteRepository _repo;

    public GetIncidentesHandler(IIncidenteRepository repo) => _repo = repo;

    public async Task<List<IncidenteDto>> Handle(GetIncidentesQuery request, CancellationToken ct)
    {
        var items = await _repo.GetAllAsync();
        return items.Select(Map).ToList();
    }

    private static IncidenteDto Map(IncidenteCarretera i) => new()
    {
        Id = i.Id, Ruta = i.Ruta, Tramo = i.Tramo, Zona = i.Zona,
        Latitud = i.Latitud, Longitud = i.Longitud,
        Sector = i.Sector, ProgInicio = i.ProgInicio,
        NivelAlerta = i.NivelAlerta, Estado = i.Estado,
        Evento = i.Evento, Clima = i.Clima,
        HorarioCorte = i.HorarioCorte, Desvio = i.Desvio,
        Descripcion = i.Descripcion, FotoUrl = i.FotoUrl,
        FechaIncidente = i.FechaIncidente,
        FechaActualizacion = i.FechaActualizacion,
        Fuente = i.Fuente, IsManual = i.IsManual,
        CreadoPor = i.CreadoPor
    };
}

public class GetIncidenteByIdHandler : IRequestHandler<GetIncidenteByIdQuery, IncidenteDto?>
{
    private readonly IIncidenteRepository _repo;

    public GetIncidenteByIdHandler(IIncidenteRepository repo) => _repo = repo;

    public async Task<IncidenteDto?> Handle(GetIncidenteByIdQuery request, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(request.Id);
        return item == null ? null : Map(item);
    }

    private static IncidenteDto Map(IncidenteCarretera i) => new()
    {
        Id = i.Id, Ruta = i.Ruta, Tramo = i.Tramo, Zona = i.Zona,
        Latitud = i.Latitud, Longitud = i.Longitud,
        Sector = i.Sector, ProgInicio = i.ProgInicio,
        NivelAlerta = i.NivelAlerta, Estado = i.Estado,
        Evento = i.Evento, Clima = i.Clima,
        HorarioCorte = i.HorarioCorte, Desvio = i.Desvio,
        Descripcion = i.Descripcion, FotoUrl = i.FotoUrl,
        FechaIncidente = i.FechaIncidente,
        FechaActualizacion = i.FechaActualizacion,
        Fuente = i.Fuente, IsManual = i.IsManual,
        CreadoPor = i.CreadoPor
    };
}

public class CreateIncidenteHandler : IRequestHandler<CreateIncidenteCommand, IncidenteMutationResult>
{
    private readonly IIncidenteRepository _repo;

    public CreateIncidenteHandler(IIncidenteRepository repo) => _repo = repo;

    public async Task<IncidenteMutationResult> Handle(CreateIncidenteCommand request, CancellationToken ct)
    {
        var dto = request.Data;
        var incidente = new IncidenteCarretera
        {
            Ruta = dto.Ruta, Tramo = dto.Tramo, Zona = dto.Zona,
            Latitud = dto.Latitud, Longitud = dto.Longitud,
            Sector = dto.Sector, ProgInicio = dto.ProgInicio,
            NivelAlerta = dto.NivelAlerta,
            Estado = string.IsNullOrEmpty(dto.Estado) ? "Activo" : dto.Estado,
            Evento = dto.Evento, Clima = dto.Clima,
            HorarioCorte = dto.HorarioCorte, Desvio = dto.Desvio,
            Descripcion = dto.Descripcion, FotoUrl = dto.FotoUrl,
            FechaIncidente = dto.FechaIncidente ?? DateTime.UtcNow,
            FechaActualizacion = DateTime.UtcNow,
            Fuente = "Manual", IsManual = true,
            CreadoPor = request.Email,
            IdRegistroAbc = (int)DateTime.UtcNow.Ticks
        };

        _repo.Add(incidente);
        await _repo.SaveChangesAsync();

        return new IncidenteMutationResult
        {
            Success = true,
            Action = MutationAction.Created,
            Data = Map(incidente)
        };
    }

    private static IncidenteDto Map(IncidenteCarretera i) => new()
    {
        Id = i.Id, Ruta = i.Ruta, Tramo = i.Tramo, Zona = i.Zona,
        Latitud = i.Latitud, Longitud = i.Longitud,
        Sector = i.Sector, ProgInicio = i.ProgInicio,
        NivelAlerta = i.NivelAlerta, Estado = i.Estado,
        Evento = i.Evento, Clima = i.Clima,
        HorarioCorte = i.HorarioCorte, Desvio = i.Desvio,
        Descripcion = i.Descripcion, FotoUrl = i.FotoUrl,
        FechaIncidente = i.FechaIncidente,
        FechaActualizacion = i.FechaActualizacion,
        Fuente = i.Fuente, IsManual = i.IsManual,
        CreadoPor = i.CreadoPor
    };
}

public class UpdateIncidenteHandler : IRequestHandler<UpdateIncidenteCommand, IncidenteMutationResult>
{
    private readonly IIncidenteRepository _repo;

    public UpdateIncidenteHandler(IIncidenteRepository repo) => _repo = repo;

    public async Task<IncidenteMutationResult> Handle(UpdateIncidenteCommand request, CancellationToken ct)
    {
        var incidente = await _repo.GetByIdAsync(request.Id);
        if (incidente == null)
        {
            return new IncidenteMutationResult { Success = false, Action = MutationAction.None, ErrorMessage = "Incidente no encontrado" };
        }

        if (!incidente.IsManual)
        {
            return new IncidenteMutationResult { Success = false, Action = MutationAction.None, ErrorMessage = "Solo se pueden editar incidentes creados manualmente" };
        }

        var dto = request.Data;
        incidente.Ruta = dto.Ruta;
        incidente.Tramo = dto.Tramo;
        incidente.Zona = dto.Zona;
        incidente.Latitud = dto.Latitud;
        incidente.Longitud = dto.Longitud;
        incidente.Sector = dto.Sector;
        incidente.ProgInicio = dto.ProgInicio;
        incidente.NivelAlerta = dto.NivelAlerta;
        incidente.Estado = dto.Estado;
        incidente.Evento = dto.Evento;
        incidente.Clima = dto.Clima;
        incidente.HorarioCorte = dto.HorarioCorte;
        incidente.Desvio = dto.Desvio;
        incidente.Descripcion = dto.Descripcion;
        incidente.FotoUrl = dto.FotoUrl;
        incidente.FechaIncidente = dto.FechaIncidente ?? incidente.FechaIncidente;
        incidente.FechaActualizacion = DateTime.UtcNow;

        await _repo.SaveChangesAsync();

        return new IncidenteMutationResult
        {
            Success = true,
            Action = MutationAction.Updated,
            Data = Map(incidente)
        };
    }

    private static IncidenteDto Map(IncidenteCarretera i) => new()
    {
        Id = i.Id, Ruta = i.Ruta, Tramo = i.Tramo, Zona = i.Zona,
        Latitud = i.Latitud, Longitud = i.Longitud,
        Sector = i.Sector, ProgInicio = i.ProgInicio,
        NivelAlerta = i.NivelAlerta, Estado = i.Estado,
        Evento = i.Evento, Clima = i.Clima,
        HorarioCorte = i.HorarioCorte, Desvio = i.Desvio,
        Descripcion = i.Descripcion, FotoUrl = i.FotoUrl,
        FechaIncidente = i.FechaIncidente,
        FechaActualizacion = i.FechaActualizacion,
        Fuente = i.Fuente, IsManual = i.IsManual,
        CreadoPor = i.CreadoPor
    };
}

public class DeleteIncidenteHandler : IRequestHandler<DeleteIncidenteCommand, IncidenteMutationResult>
{
    private readonly IIncidenteRepository _repo;
    private readonly IAuditService _audit;

    public DeleteIncidenteHandler(IIncidenteRepository repo, IAuditService audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public async Task<IncidenteMutationResult> Handle(DeleteIncidenteCommand request, CancellationToken ct)
    {
        var incidente = await _repo.GetByIdAsync(request.Id);
        if (incidente == null)
        {
            return new IncidenteMutationResult { Success = false, Action = MutationAction.None, ErrorMessage = "Incidente no encontrado" };
        }

        if (!incidente.IsManual)
        {
            return new IncidenteMutationResult { Success = false, Action = MutationAction.None, ErrorMessage = "Solo se pueden eliminar incidentes creados manualmente" };
        }

        await _audit.LogAsync("DELETE", "Incidente", incidente.Id, incidente, null);

        _repo.Remove(incidente);
        await _repo.SaveChangesAsync();

        return new IncidenteMutationResult
        {
            Success = true,
            Action = MutationAction.Deleted,
            DeletedId = incidente.Id
        };
    }
}
