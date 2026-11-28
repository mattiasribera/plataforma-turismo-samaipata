using AutoMapper;
using Samaipata.Core.Entities;
using Samaipata.API.DTOs;

namespace Samaipata.API.Mapping;

/// <summary>
/// AutoMapper maps that involve API-only DTOs. Entity/Application DTO maps live in
/// <c>Samaipata.Application.Mapping.ApplicationMappingProfile</c>.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ── Portal Config ─────────────────────────────────────────
        CreateMap<UpdatePortalConfigDto, Samaipata.Application.Commands.PortalConfigDto>();

        // ── Contacto ──────────────────────────────────────────────
        CreateMap<Contacto, ContactoDto>();
    }
}

public static class MappingExtensions
{
    public static string? FormatTimeSpan(TimeSpan? timeSpan)
    {
        return timeSpan?.ToString(@"hh\:mm");
    }

    public static string FormatEnum<T>(T value) where T : Enum
    {
        return value.ToString();
    }
}
