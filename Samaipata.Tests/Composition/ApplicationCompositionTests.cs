using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Guards the Application layer composition: command validators, the MediatR validation pipeline and the
/// AutoMapper maps must stay registered after they moved from the API into Samaipata.Application.
/// </summary>
public sealed class ApplicationCompositionTests : IClassFixture<SamaipataApiFactory>
{
    private readonly SamaipataApiFactory _factory;

    public ApplicationCompositionTests(SamaipataApiFactory factory) => _factory = factory;

    public static TheoryData<Type, object> InvalidRequests() => new()
    {
        { typeof(CreateAtractivoCommand), new CreateAtractivoCommand(new CreateAtractivoDto()) },
        { typeof(UpdateAtractivoCommand), new UpdateAtractivoCommand(Guid.Empty, new UpdateAtractivoDto()) },
        { typeof(CreateItinerarioCommand), new CreateItinerarioCommand(new SaveItinerarioDto()) },
        { typeof(UpdateItinerarioCommand), new UpdateItinerarioCommand(Guid.NewGuid(), new SaveItinerarioDto()) },
        { typeof(CreateNoticiaCommand), new CreateNoticiaCommand(string.Empty, null, null, string.Empty, null, "Borrador", null, null) },
        { typeof(UpdateNoticiaCommand), new UpdateNoticiaCommand(Guid.NewGuid(), new string('x', 201), null, null, null, null, null, null, null) },
        { typeof(SavePlanViajeCommand), new SavePlanViajeCommand(new SavePlanViajeDto()) },
        { typeof(BroadcastAlertaDto), new BroadcastAlertaDto() },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Validator_ResolvesFromContainer_AndRejectsInvalidInstance(Type requestType, object invalid)
    {
        using var scope = _factory.Services.CreateScope();
        var validatorType = typeof(IValidator<>).MakeGenericType(requestType);

        var validators = scope.ServiceProvider.GetServices(validatorType).Cast<IValidator>().ToList();

        validators.Should().ContainSingle();
        var context = new ValidationContext<object>(invalid);
        var result = await validators[0].ValidateAsync(context);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Mediator_BlocksInvalidCommand_ThroughValidationBehavior()
    {
        using var scope = _factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var send = () => mediator.Send(new CreateNoticiaCommand(string.Empty, null, null, string.Empty, null, "Borrador", null, null));

        await send.Should().ThrowAsync<ValidationException>();
    }

    // Characterized from the single API MappingProfile before it was split (S3).
    private static readonly string[] ExpectedTypeMaps =
    [
        "Samaipata.API.DTOs.UpdatePortalConfigDto -> Samaipata.Application.Commands.PortalConfigDto",
        "Samaipata.Application.DTOs.CreateAtractivoDto -> Samaipata.Core.Entities.Atractivo",
        "Samaipata.Application.DTOs.ImagenDto -> Samaipata.Core.Entities.AtractivoImagen",
        "Samaipata.Application.DTOs.SaveItinerarioDto -> Samaipata.Core.Entities.Itinerario",
        "Samaipata.Application.DTOs.SaveItinerarioItemDto -> Samaipata.Core.Entities.ItinerarioItem",
        "Samaipata.Application.DTOs.SavePlanViajeDto -> Samaipata.Core.Entities.PlanViaje",
        "Samaipata.Application.DTOs.SavePlanViajeItemDto -> Samaipata.Core.Entities.PlanViajeItem",
        "Samaipata.Application.DTOs.UpdateAtractivoDto -> Samaipata.Core.Entities.Atractivo",
        "Samaipata.Core.Entities.Atractivo -> Samaipata.Application.DTOs.AtractivoResponseDto",
        "Samaipata.Core.Entities.AtractivoImagen -> Samaipata.Application.DTOs.AtractivoImagenDto",
        "Samaipata.Core.Entities.Categoria -> Samaipata.Application.DTOs.CategoriaDto",
        "Samaipata.Core.Entities.Contacto -> Samaipata.API.DTOs.ContactoDto",
        "Samaipata.Core.Entities.Etiqueta -> Samaipata.Application.DTOs.EtiquetaDto",
        "Samaipata.Core.Entities.Itinerario -> Samaipata.Application.DTOs.ItinerarioDto",
        "Samaipata.Core.Entities.ItinerarioItem -> Samaipata.Application.DTOs.ItinerarioItemDto",
        "Samaipata.Core.Entities.PlanViaje -> Samaipata.Application.DTOs.PlanViajeDto",
        "Samaipata.Core.Entities.PlanViajeItem -> Samaipata.Application.DTOs.PlanViajeItemDto",
        "Samaipata.Core.Entities.Ubicacion -> Samaipata.Application.DTOs.UbicacionDto",
    ];

    [Fact]
    public void Mapper_FromContainer_HasEveryTypeMapUsedBeforeTheSplit()
    {
        using var scope = _factory.Services.CreateScope();
        var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();

        var typeMaps = mapper.ConfigurationProvider.Internal().GetAllTypeMaps()
            .Select(t => $"{t.SourceType.FullName} -> {t.DestinationType.FullName}");

        typeMaps.Should().BeEquivalentTo(ExpectedTypeMaps);
    }
}
