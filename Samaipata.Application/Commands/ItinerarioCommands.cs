using MediatR;
using Samaipata.Application.DTOs;

// ReSharper disable once CheckNamespace

namespace Samaipata.Application.Commands;

public record GetAllItinerariosQuery(int Page = 1, int PageSize = 10) : IRequest<PagedResult<ItinerarioDto>>;

public record GetItinerarioByIdQuery(Guid Id) : IRequest<ItinerarioDto?>;

public record CreateItinerarioCommand(SaveItinerarioDto Dto) : IRequest<ItinerarioDto>;

public record UpdateItinerarioCommand(Guid Id, SaveItinerarioDto Dto) : IRequest<ItinerarioDto?>;

public record DeleteItinerarioCommand(Guid Id) : IRequest<bool>;
