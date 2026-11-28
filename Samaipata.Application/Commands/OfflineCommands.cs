using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Offline bundle for a zone ("todas", case-insensitive, returns every zone). Anonymous.</summary>
public record GetOfflineBundleQuery(string Zona) : IRequest<OfflineBundleDto>;
