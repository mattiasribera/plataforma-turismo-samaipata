using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Lists every (not deleted) location.</summary>
public record GetUbicacionesQuery : IRequest<List<UbicacionReadDto>>;

/// <summary>Returns one location by id, or null when it does not exist.</summary>
public record GetUbicacionByIdQuery(Guid Id) : IRequest<UbicacionReadDto?>;

/// <summary>
/// Creates a location. A blank <see cref="Slug"/> is generated from <see cref="Nombre"/>; the slug is then made
/// unique by appending <c>-1</c>, <c>-2</c>, ...
/// </summary>
public record CreateUbicacionCommand(string Nombre, string? Slug, double? Latitud, double? Longitud, string? Direccion)
    : IRequest<UbicacionReadDto>;

/// <summary>
/// Overwrites a location with the sent fields. A blank <see cref="Slug"/> is generated from <see cref="Nombre"/>
/// and a changed one is made unique (same rule as create); an unchanged slug is kept. Returns false when it does
/// not exist.
/// </summary>
public record UpdateUbicacionCommand(Guid Id, string Nombre, string? Slug, double? Latitud, double? Longitud, string? Direccion)
    : IRequest<bool>;

/// <summary>Soft-deletes a location that has no attractions or services.</summary>
public record DeleteUbicacionCommand(Guid Id) : IRequest<DeleteUbicacionResult>;

/// <summary>Outcome of <see cref="DeleteUbicacionCommand"/>.</summary>
public enum DeleteUbicacionOutcome { Deleted, NotFound, HasDependencies }

/// <summary>Result of <see cref="DeleteUbicacionCommand"/>; counts are set for <see cref="DeleteUbicacionOutcome.HasDependencies"/>.</summary>
public record DeleteUbicacionResult(DeleteUbicacionOutcome Outcome, int AtractivosCount = 0, int ServiciosCount = 0);

/// <summary>Moves every attraction and service of one location to another.</summary>
public record MoverUbicacionDependenciasCommand(Guid OrigenId, Guid DestinoId) : IRequest<MoverUbicacionResult>;

/// <summary>Outcome of <see cref="MoverUbicacionDependenciasCommand"/>.</summary>
public enum MoverUbicacionOutcome { Moved, OrigenNotFound, DestinoNotFound }

/// <summary>Result of <see cref="MoverUbicacionDependenciasCommand"/>; counts are set when moved.</summary>
public record MoverUbicacionResult(MoverUbicacionOutcome Outcome, int AtractivosMovidos = 0, int ServiciosMovidos = 0);
