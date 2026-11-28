using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Samaipata.Application.Commands;
using Samaipata.Application.Handlers;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Tests;

/// <summary>Handler tests for the offline bundle with a fake read port (zone filter for atractivos, servicios and alertas; precache list).</summary>
public class OfflineHandlersTests
{
    private readonly Mock<IOfflineBundleReader> _reader = new();

    private GetOfflineBundleQueryHandler Handler() => new(_reader.Object, NullLogger<GetOfflineBundleQueryHandler>.Instance);

    [Theory]
    [InlineData("todas", null)]
    [InlineData("Todas", null)]
    [InlineData("Fortín", "fortín")]
    public async Task Handle_PassesLowercaseZonaOrNullForTodas(string zona, string? expectedFilter)
    {
        _reader.Setup(r => r.GetAtractivosAsync(It.IsAny<string?>())).ReturnsAsync(new List<Atractivo>());
        _reader.Setup(r => r.GetServiciosAsync(It.IsAny<string?>())).ReturnsAsync(new List<Servicio>());
        _reader.Setup(r => r.GetAlertasActivasAsync(It.IsAny<string?>())).ReturnsAsync(new List<AlertaLocal>());

        var bundle = await Handler().Handle(new GetOfflineBundleQuery(zona), CancellationToken.None);

        bundle.Zona.Should().Be(zona);
        bundle.Version.Should().Be(1);
        _reader.Verify(r => r.GetAtractivosAsync(expectedFilter), Times.Once);
        _reader.Verify(r => r.GetServiciosAsync(expectedFilter), Times.Once);
        _reader.Verify(r => r.GetAlertasActivasAsync(expectedFilter), Times.Once);
    }

    [Fact]
    public async Task Handle_PrecacheIsDistinct_AtractivoImagesFirst()
    {
        var atractivo = new Atractivo { Nombre = "A", Imagenes = [new AtractivoImagen { Url = "u2", Orden = 1 }, new AtractivoImagen { Url = "u1", Orden = 0 }] };
        var servicio = new Servicio { Nombre = "S", Imagenes = [new ServicioImagen { Url = "u1" }, new ServicioImagen { Url = "u3" }] };
        _reader.Setup(r => r.GetAtractivosAsync(It.IsAny<string?>())).ReturnsAsync([atractivo]);
        _reader.Setup(r => r.GetServiciosAsync(It.IsAny<string?>())).ReturnsAsync([servicio]);
        _reader.Setup(r => r.GetAlertasActivasAsync(It.IsAny<string?>())).ReturnsAsync(new List<AlertaLocal>());

        var bundle = await Handler().Handle(new GetOfflineBundleQuery("todas"), CancellationToken.None);

        // Precache keeps the loaded collection order; the DTO images are sorted by Orden.
        bundle.ImagenesPrecache.Should().Equal("u2", "u1", "u3");
        bundle.Atractivos.Single().Imagenes.Select(i => i.Url).Should().Equal("u1", "u2");
    }
}
