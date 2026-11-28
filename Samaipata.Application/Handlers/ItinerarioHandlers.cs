using AutoMapper;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using System.Text.RegularExpressions;

namespace Samaipata.Application.Handlers;

public partial class GetAllItinerariosHandler : IRequestHandler<GetAllItinerariosQuery, PagedResult<ItinerarioDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public GetAllItinerariosHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PagedResult<ItinerarioDto>> Handle(GetAllItinerariosQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _uow.Itinerarios.GetPagedAsync(request.Page, request.PageSize);
        var dtos = _mapper.Map<List<ItinerarioDto>>(items);
        return new PagedResult<ItinerarioDto>(dtos, totalCount, request.Page, request.PageSize);
    }
}

public class GetItinerarioByIdHandler : IRequestHandler<GetItinerarioByIdQuery, ItinerarioDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public GetItinerarioByIdHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<ItinerarioDto?> Handle(GetItinerarioByIdQuery request, CancellationToken cancellationToken)
    {
        var itinerario = await _uow.Itinerarios.GetByIdWithItemsAsync(request.Id);
        return itinerario == null ? null : _mapper.Map<ItinerarioDto>(itinerario);
    }
}

public partial class CreateItinerarioHandler : IRequestHandler<CreateItinerarioCommand, ItinerarioDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public CreateItinerarioHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<ItinerarioDto> Handle(CreateItinerarioCommand request, CancellationToken cancellationToken)
    {
        var itinerario = _mapper.Map<Itinerario>(request.Dto);
        itinerario.Id = Guid.NewGuid();

        if (string.IsNullOrWhiteSpace(itinerario.Slug))
            itinerario.Slug = GenerateSlug(itinerario.Titulo);

        foreach (var item in itinerario.Items)
        {
            item.Id = Guid.NewGuid();
            item.ItinerarioId = itinerario.Id;
        }

        await _uow.Itinerarios.AddAsync(itinerario);
        await _uow.SaveChangesAsync(cancellationToken);

        var created = await _uow.Itinerarios.GetByIdWithItemsAsync(itinerario.Id);
        return _mapper.Map<ItinerarioDto>(created);
    }

    private static string GenerateSlug(string titulo)
    {
        var slug = SlugRegex().Replace(titulo.ToLowerInvariant(), "-");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');
        return slug.Length > 200 ? slug[..200] : slug;
    }

    [GeneratedRegex(@"[^a-z0-9\-\u00f1\u00d1]+")]
    private static partial Regex SlugRegex();
}

public partial class UpdateItinerarioHandler : IRequestHandler<UpdateItinerarioCommand, ItinerarioDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public UpdateItinerarioHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<ItinerarioDto?> Handle(UpdateItinerarioCommand request, CancellationToken cancellationToken)
    {
        var itinerario = await _uow.Itinerarios.GetByIdWithItemsAsync(request.Id);
        if (itinerario == null) return null;

        _mapper.Map(request.Dto, itinerario);
        itinerario.UpdatedAt = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(itinerario.Slug))
            itinerario.Slug = GenerateSlug(itinerario.Titulo);

        foreach (var existingItem in itinerario.Items.Where(i => !i.IsDeleted))
        {
            existingItem.IsDeleted = true;
            existingItem.DeletedAt = DateTime.UtcNow;
        }

        if (request.Dto.Items != null)
        {
            foreach (var itemDto in request.Dto.Items)
            {
                itinerario.Items.Add(new ItinerarioItem
                {
                    Id = Guid.NewGuid(),
                    ItinerarioId = itinerario.Id,
                    DiaNumero = itemDto.DiaNumero,
                    Orden = itemDto.Orden,
                    Titulo = itemDto.Titulo,
                    Descripcion = itemDto.Descripcion,
                    HoraInicio = itemDto.HoraInicio,
                    HoraFin = itemDto.HoraFin,
                    AtractivoId = itemDto.AtractivoId,
                    Notas = itemDto.Notas,
                });
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);

        var updated = await _uow.Itinerarios.GetByIdWithItemsAsync(request.Id);
        return _mapper.Map<ItinerarioDto>(updated);
    }

    private static string GenerateSlug(string titulo)
    {
        var slug = SlugRegex().Replace(titulo.ToLowerInvariant(), "-");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');
        return slug.Length > 200 ? slug[..200] : slug;
    }

    [GeneratedRegex(@"[^a-z0-9\-\u00f1\u00d1]+")]
    private static partial Regex SlugRegex();
}

public class DeleteItinerarioHandler : IRequestHandler<DeleteItinerarioCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeleteItinerarioHandler(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<bool> Handle(DeleteItinerarioCommand request, CancellationToken cancellationToken)
    {
        var itinerario = await _uow.Itinerarios.GetByIdWithItemsAsync(request.Id);
        if (itinerario == null) return false;

        itinerario.IsDeleted = true;
        itinerario.DeletedAt = DateTime.UtcNow;

        foreach (var item in itinerario.Items.Where(i => !i.IsDeleted))
        {
            item.IsDeleted = true;
            item.DeletedAt = DateTime.UtcNow;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }
}
