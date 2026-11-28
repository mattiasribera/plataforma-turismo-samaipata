using AutoMapper;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;

namespace Samaipata.Application.Mapping;

/// <summary>
/// AutoMapper maps between Core entities and Application DTOs used by the MediatR handlers.
/// Maps that involve API-only DTOs stay in the API's <c>MappingProfile</c>.
/// </summary>
public class ApplicationMappingProfile : Profile
{
    /// <summary>Creates the entity/DTO maps used by the Application layer.</summary>
    public ApplicationMappingProfile()
    {
        CreateMap<Atractivo, AtractivoResponseDto>()
            .ForMember(dest => dest.Ubicacion, opt => opt.MapFrom(src => src.Ubicacion))
            .ForMember(dest => dest.Categoria, opt => opt.MapFrom(src => src.Categoria))
            .ForMember(dest => dest.Etiquetas, opt => opt.MapFrom(src => src.AtractivoEtiquetas.Select(ae => ae.Etiqueta)))
            .ForMember(dest => dest.Imagenes, opt => opt.MapFrom(src => src.Imagenes));

        CreateMap<Ubicacion, UbicacionDto>();
        CreateMap<Categoria, CategoriaDto>();
        CreateMap<Etiqueta, EtiquetaDto>();
        CreateMap<AtractivoImagen, AtractivoImagenDto>();
        CreateMap<ImagenDto, AtractivoImagen>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.AtractivoId, opt => opt.Ignore())
            .ForMember(dest => dest.Atractivo, opt => opt.Ignore());

        CreateMap<CreateAtractivoDto, Atractivo>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Imagenes, opt => opt.MapFrom(src => src.Imagenes))
            .ForMember(dest => dest.Ubicacion, opt => opt.Ignore())
            .ForMember(dest => dest.Categoria, opt => opt.Ignore());

        CreateMap<UpdateAtractivoDto, Atractivo>()
            .ForMember(dest => dest.Imagenes, opt => opt.MapFrom(src => src.Imagenes));

        // ── PlanViaje ──────────────────────────────────────────────
        CreateMap<PlanViaje, PlanViajeDto>()
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items.Where(i => !i.IsDeleted)));

        CreateMap<PlanViajeItem, PlanViajeItemDto>();

        CreateMap<SavePlanViajeDto, PlanViaje>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items))
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore());

        CreateMap<SavePlanViajeItemDto, PlanViajeItem>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.PlanViajeId, opt => opt.Ignore())
            .ForMember(dest => dest.PlanViaje, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore());

        // ── Itinerario ─────────────────────────────────────────────
        CreateMap<Itinerario, ItinerarioDto>()
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items.Where(i => !i.IsDeleted)));

        CreateMap<ItinerarioItem, ItinerarioItemDto>();

        // Mapping único para CREATE y UPDATE:
        // - CREATE: handler asigna Id = Guid.NewGuid() explícitamente post-mapping
        // - UPDATE: _mapper.Map(dto, existing) preserva el Id de la entidad existente
        CreateMap<SaveItinerarioDto, Itinerario>()
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items))
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.Slug, opt => opt.Condition(src => !string.IsNullOrWhiteSpace(src.Slug)));

        CreateMap<SaveItinerarioItemDto, ItinerarioItem>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.ItinerarioId, opt => opt.Ignore())
            .ForMember(dest => dest.Itinerario, opt => opt.Ignore())
            .ForMember(dest => dest.Atractivo, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore());
    }
}
