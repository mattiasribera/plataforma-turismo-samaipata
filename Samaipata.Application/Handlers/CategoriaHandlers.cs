using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the Categorias vertical.</summary>
public static class CategoriaMapping
{
    public static CategoriaReadDto ToReadDto(Categoria c) => new()
    {
        Id = c.Id,
        Nombre = c.Nombre,
        Slug = c.Slug,
        Tipo = c.Tipo,
        Icono = c.Icono,
        Color = c.Color,
        OrdenDisplay = c.OrdenDisplay,
        EsActiva = c.EsActiva,
    };

    /// <summary>Copies the editable fields as sent (nulls included), leaving Id, Color and audit fields alone.</summary>
    public static void Apply(Categoria target, string nombre, string slug, string? tipo, string? icono, int ordenDisplay, bool esActiva)
    {
        target.Nombre = nombre;
        target.Slug = slug;
        target.Tipo = tipo!;
        target.Icono = icono;
        target.OrdenDisplay = ordenDisplay;
        target.EsActiva = esActiva;
    }
}

public class GetCategoriasHandler : IRequestHandler<GetCategoriasQuery, List<CategoriaReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetCategoriasHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CategoriaReadDto>> Handle(GetCategoriasQuery request, CancellationToken ct)
    {
        var categorias = await _uow.Categorias.FindAsync(c => c.EsActiva);
        return categorias.Select(CategoriaMapping.ToReadDto).ToList();
    }
}

public class GetCategoriaByIdHandler : IRequestHandler<GetCategoriaByIdQuery, CategoriaReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetCategoriaByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<CategoriaReadDto?> Handle(GetCategoriaByIdQuery request, CancellationToken ct)
    {
        var categoria = await _uow.Categorias.GetByIdAsync(request.Id);
        return categoria == null ? null : CategoriaMapping.ToReadDto(categoria);
    }
}

public class GetCategoriaBySlugHandler : IRequestHandler<GetCategoriaBySlugQuery, CategoriaReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetCategoriaBySlugHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<CategoriaReadDto?> Handle(GetCategoriaBySlugQuery request, CancellationToken ct)
    {
        var categoria = await _uow.Categorias.GetBySlugAsync(request.Slug);
        return categoria == null ? null : CategoriaMapping.ToReadDto(categoria);
    }
}

public class CreateCategoriaHandler : IRequestHandler<CreateCategoriaCommand, CategoriaReadDto>
{
    private readonly IUnitOfWork _uow;

    public CreateCategoriaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<CategoriaReadDto> Handle(CreateCategoriaCommand request, CancellationToken ct)
    {
        var categoria = new Categoria();
        CategoriaMapping.Apply(categoria, request.Nombre, request.Slug, request.Tipo, request.Icono, request.OrdenDisplay, request.EsActiva);
        categoria.Id = Guid.NewGuid();

        await _uow.Categorias.AddAsync(categoria);
        await _uow.SaveChangesAsync(ct);

        return CategoriaMapping.ToReadDto(categoria);
    }
}

public class UpdateCategoriaHandler : IRequestHandler<UpdateCategoriaCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public UpdateCategoriaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(UpdateCategoriaCommand request, CancellationToken ct)
    {
        var categoria = await _uow.Categorias.GetByIdAsync(request.Id);
        if (categoria == null) return false;

        CategoriaMapping.Apply(categoria, request.Nombre, request.Slug, request.Tipo, request.Icono, request.OrdenDisplay, request.EsActiva);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteCategoriaHandler : IRequestHandler<DeleteCategoriaCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeleteCategoriaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteCategoriaCommand request, CancellationToken ct)
    {
        var categoria = await _uow.Categorias.GetByIdAsync(request.Id);
        if (categoria == null) return false;

        categoria.EsActiva = false;
        await _uow.Categorias.UpdateAsync(categoria);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
