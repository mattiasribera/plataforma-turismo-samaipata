using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the Contactos vertical.</summary>
public static class ContactoMapping
{
    public static ContactoListItemDto ToListItem(Contacto c) => new()
    {
        Id = c.Id,
        Nombre = c.Nombre,
        Email = c.Email,
        Telefono = c.Telefono,
        Mensaje = c.Mensaje,
        Fecha = c.CreatedAt,
    };
}

public class GetContactosHandler : IRequestHandler<GetContactosQuery, ContactosPagedResponseDto>
{
    private readonly IUnitOfWork _uow;

    public GetContactosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ContactosPagedResponseDto> Handle(GetContactosQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, GetContactosQuery.MaxPageSize);

        var (items, total) = await _uow.Contactos.GetPagedAsync(request.Search, page, pageSize);

        return new ContactosPagedResponseDto
        {
            Data = items.Select(ContactoMapping.ToListItem).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
        };
    }
}

public class CreateContactoHandler : IRequestHandler<CreateContactoCommand, ContactoListItemDto>
{
    private readonly IUnitOfWork _uow;

    public CreateContactoHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ContactoListItemDto> Handle(CreateContactoCommand request, CancellationToken ct)
    {
        var contacto = new Contacto
        {
            Id = Guid.NewGuid(),
            Nombre = request.Nombre?.Trim() ?? string.Empty,
            Email = request.Email.Trim(),
            Telefono = NullIfBlank(request.Telefono),
            Mensaje = NullIfBlank(request.Mensaje),
            CreatedAt = DateTime.UtcNow,
        };

        await _uow.Contactos.AddAsync(contacto);
        await _uow.SaveChangesAsync(ct);

        return ContactoMapping.ToListItem(contacto);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public class DeleteContactoHandler : IRequestHandler<DeleteContactoCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeleteContactoHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteContactoCommand request, CancellationToken ct)
    {
        var contacto = await _uow.Contactos.GetByIdAsync(request.Id);
        if (contacto == null) return false;

        contacto.IsDeleted = true;
        contacto.DeletedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
