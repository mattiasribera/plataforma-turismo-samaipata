using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Lists the active categories.</summary>
public record GetCategoriasQuery : IRequest<List<CategoriaReadDto>>;

/// <summary>Returns one category (active or not) by id, or null when it does not exist.</summary>
public record GetCategoriaByIdQuery(Guid Id) : IRequest<CategoriaReadDto?>;

/// <summary>Returns one category (active or not) by slug, or null when it does not exist.</summary>
public record GetCategoriaBySlugQuery(string Slug) : IRequest<CategoriaReadDto?>;

/// <summary>
/// Creates a category. Every field is copied as sent: a null <see cref="Tipo"/> replaces the entity default.
/// </summary>
public record CreateCategoriaCommand(string Nombre, string Slug, string? Tipo, string? Icono, int OrdenDisplay, bool EsActiva)
    : IRequest<CategoriaReadDto>;

/// <summary>
/// Overwrites the editable fields of a category (Color is not editable here). Returns false when it does not exist.
/// </summary>
public record UpdateCategoriaCommand(Guid Id, string Nombre, string Slug, string? Tipo, string? Icono, int OrdenDisplay, bool EsActiva)
    : IRequest<bool>;

/// <summary>Deactivates a category (no soft delete). Returns false when it does not exist.</summary>
public record DeleteCategoriaCommand(Guid Id) : IRequest<bool>;
