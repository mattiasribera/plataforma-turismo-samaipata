using System.Text.RegularExpressions;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping and slug rules for the Ubicaciones vertical.</summary>
public static class UbicacionMapping
{
    public static UbicacionReadDto ToReadDto(Ubicacion u) => new()
    {
        Id = u.Id,
        Nombre = u.Nombre,
        Slug = u.Slug,
        Latitud = u.Latitud,
        Longitud = u.Longitud,
        Direccion = u.Direccion,
        CreatedAt = u.CreatedAt,
        UpdatedAt = u.UpdatedAt,
    };

    /// <summary>Copies the sent fields as-is; the slug is set by the caller (see <see cref="EnsureUniqueSlugAsync"/>).</summary>
    public static void Apply(Ubicacion target, string nombre, double? latitud, double? longitud, string? direccion)
    {
        target.Nombre = nombre;
        target.Latitud = latitud;
        target.Longitud = longitud;
        target.Direccion = direccion;
    }

    /// <summary>Lowercase ASCII letters, digits and dashes; a random 8-char slug when nothing is left.</summary>
    public static string GenerateSlug(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Guid.NewGuid().ToString("N")[..8];

        var slug = text.ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');

        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }

    /// <summary>Appends <c>-1</c>, <c>-2</c>, ... until no other location uses the slug.</summary>
    public static async Task<string> EnsureUniqueSlugAsync(IUbicacionRepository repository, string slug, Guid? excludeId = null)
    {
        var originalSlug = slug;
        var counter = 1;
        var uniqueSlug = slug;

        while ((await repository.FindAsync(u => u.Slug == uniqueSlug && u.Id != excludeId)).Any())
        {
            uniqueSlug = $"{originalSlug}-{counter}";
            counter++;
        }

        return uniqueSlug;
    }
}

public class GetUbicacionesHandler : IRequestHandler<GetUbicacionesQuery, List<UbicacionReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetUbicacionesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<UbicacionReadDto>> Handle(GetUbicacionesQuery request, CancellationToken ct)
    {
        var ubicaciones = await _uow.Ubicaciones.GetAllAsync();
        return ubicaciones.Select(UbicacionMapping.ToReadDto).ToList();
    }
}

public class GetUbicacionByIdHandler : IRequestHandler<GetUbicacionByIdQuery, UbicacionReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetUbicacionByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<UbicacionReadDto?> Handle(GetUbicacionByIdQuery request, CancellationToken ct)
    {
        var ubicacion = await _uow.Ubicaciones.GetByIdAsync(request.Id);
        return ubicacion == null ? null : UbicacionMapping.ToReadDto(ubicacion);
    }
}

public class CreateUbicacionHandler : IRequestHandler<CreateUbicacionCommand, UbicacionReadDto>
{
    private readonly IUnitOfWork _uow;

    public CreateUbicacionHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<UbicacionReadDto> Handle(CreateUbicacionCommand request, CancellationToken ct)
    {
        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? UbicacionMapping.GenerateSlug(request.Nombre)
            : request.Slug;

        slug = await UbicacionMapping.EnsureUniqueSlugAsync(_uow.Ubicaciones, slug);

        var ubicacion = new Ubicacion();
        UbicacionMapping.Apply(ubicacion, request.Nombre, request.Latitud, request.Longitud, request.Direccion);
        ubicacion.Id = Guid.NewGuid();
        ubicacion.Slug = slug;

        await _uow.Ubicaciones.AddAsync(ubicacion);
        await _uow.SaveChangesAsync(ct);

        return UbicacionMapping.ToReadDto(ubicacion);
    }
}

public class UpdateUbicacionHandler : IRequestHandler<UpdateUbicacionCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public UpdateUbicacionHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(UpdateUbicacionCommand request, CancellationToken ct)
    {
        var existing = await _uow.Ubicaciones.GetByIdAsync(request.Id);
        if (existing == null) return false;

        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            existing.Slug = await UbicacionMapping.EnsureUniqueSlugAsync(
                _uow.Ubicaciones, UbicacionMapping.GenerateSlug(request.Nombre), request.Id);
        }
        else if (request.Slug != existing.Slug)
        {
            existing.Slug = await UbicacionMapping.EnsureUniqueSlugAsync(_uow.Ubicaciones, request.Slug, request.Id);
        }

        UbicacionMapping.Apply(existing, request.Nombre, request.Latitud, request.Longitud, request.Direccion);
        await _uow.Ubicaciones.UpdateAsync(existing);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteUbicacionHandler : IRequestHandler<DeleteUbicacionCommand, DeleteUbicacionResult>
{
    private readonly IUnitOfWork _uow;

    public DeleteUbicacionHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<DeleteUbicacionResult> Handle(DeleteUbicacionCommand request, CancellationToken ct)
    {
        var ubicacion = await _uow.Ubicaciones.GetByIdAsync(request.Id);
        if (ubicacion == null) return new DeleteUbicacionResult(DeleteUbicacionOutcome.NotFound);

        var atractivosCount = (await _uow.Atractivos.FindAsync(a => a.UbicacionId == request.Id)).Count();
        var serviciosCount = (await _uow.Servicios.FindAsync(s => s.UbicacionId == request.Id)).Count();

        if (atractivosCount > 0 || serviciosCount > 0)
            return new DeleteUbicacionResult(DeleteUbicacionOutcome.HasDependencies, atractivosCount, serviciosCount);

        await _uow.Ubicaciones.DeleteAsync(request.Id);
        await _uow.SaveChangesAsync(ct);
        return new DeleteUbicacionResult(DeleteUbicacionOutcome.Deleted);
    }
}

public class MoverUbicacionDependenciasHandler : IRequestHandler<MoverUbicacionDependenciasCommand, MoverUbicacionResult>
{
    private readonly IUnitOfWork _uow;

    public MoverUbicacionDependenciasHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<MoverUbicacionResult> Handle(MoverUbicacionDependenciasCommand request, CancellationToken ct)
    {
        if (await _uow.Ubicaciones.GetByIdAsync(request.OrigenId) == null)
            return new MoverUbicacionResult(MoverUbicacionOutcome.OrigenNotFound);

        if (await _uow.Ubicaciones.GetByIdAsync(request.DestinoId) == null)
            return new MoverUbicacionResult(MoverUbicacionOutcome.DestinoNotFound);

        var atractivos = (await _uow.Atractivos.FindAsync(a => a.UbicacionId == request.OrigenId)).ToList();
        foreach (var atractivo in atractivos)
        {
            atractivo.UbicacionId = request.DestinoId;
            await _uow.Atractivos.UpdateAsync(atractivo);
        }

        var servicios = (await _uow.Servicios.FindAsync(s => s.UbicacionId == request.OrigenId)).ToList();
        foreach (var servicio in servicios)
        {
            servicio.UbicacionId = request.DestinoId;
            await _uow.Servicios.UpdateAsync(servicio);
        }

        await _uow.SaveChangesAsync(ct);

        return new MoverUbicacionResult(MoverUbicacionOutcome.Moved, atractivos.Count, servicios.Count);
    }
}
