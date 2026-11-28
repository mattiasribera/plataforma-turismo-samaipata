using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Samaipata.Application.Commands;
using Samaipata.Application.Handlers;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests;

/// <summary>
/// Servicios handlers over the real EF repositories (InMemory) behind a mocked unit of work, with fake
/// sanitizer and Cloudinary ports. The ILIKE search is covered by ServiciosPostgresCharacterizationTests.
/// </summary>
public class ServicioHandlersTests
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _uow;
    private readonly Mock<ICloudinaryService> _cloudinary = new();
    private readonly Mock<IHtmlSanitizer> _sanitizer = new();

    public ServicioHandlersTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options, AnonymousCurrentUser.Instance);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Servicios).Returns(new ServicioRepository(_context));
        uow.SetupGet(u => u.Ubicaciones).Returns(new UbicacionRepository(_context));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => _context.SaveChangesAsync(ct));
        _uow = uow.Object;

        _sanitizer.Setup(s => s.Sanitize(It.IsAny<string>())).Returns<string>(html => $"clean:{html}");
    }

    [Fact]
    public async Task GetServicios_FiltersSortsPages_AndMapsFallbacks()
    {
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Hospedaje", Slug = "hospedaje", Tipo = "Servicio" };
        _context.AddRange(categoria,
            Servicio("B", categoria.Id), Servicio("A", categoria.Id), Servicio("C", categoria.Id),
            Servicio("Otra", null), Servicio("Inactivo", categoria.Id, esActivo: false));
        await _context.SaveChangesAsync();

        var result = await new GetServiciosHandler(_uow).Handle(
            new GetServiciosQuery(2, 2, "nombre", false, null, null, "hospedaje", null), CancellationToken.None);

        result.Items.Select(i => i.Nombre).Should().Equal("C");
        result.Metadata.TotalCount.Should().Be(3);
        result.Metadata.TotalPages.Should().Be(2);
        var item = result.Items.Single();
        item.HorarioAtencion.Should().Be("Consultar");
        item.Direccion.Should().Be("Samaipata, Bolivia");
        item.Latitud.Should().Be(-18.1790);
        item.PrecioDesde.Should().Be(0);
        item.CategoriaNombre.Should().Be("Hospedaje");
    }

    [Fact]
    public async Task GetServicios_IncludeInactive_ListsInactive_ButNeverDeletedAt()
    {
        var deletedAt = Servicio("DeletedAt", null);
        deletedAt.DeletedAt = DateTime.UtcNow;
        _context.AddRange(Servicio("Activo", null), Servicio("Inactivo", null, esActivo: false), deletedAt);
        await _context.SaveChangesAsync();
        var handler = new GetServiciosHandler(_uow);

        var withInactive = await handler.Handle(
            new GetServiciosQuery(1, 10, "nombre", false, null, null, null, null, IncludeInactive: true), CancellationToken.None);
        var activeOnly = await handler.Handle(
            new GetServiciosQuery(1, 10, "nombre", false, null, null, null, null), CancellationToken.None);

        withInactive.Items.Select(i => i.Nombre).Should().Equal("Activo", "Inactivo");
        withInactive.Metadata.TotalCount.Should().Be(2);
        activeOnly.Items.Select(i => i.Nombre).Should().Equal("Activo");
    }

    [Fact]
    public async Task GetServicioById_IncludeInactive_ReturnsInactive_ButNeverDeletedAt()
    {
        var inactive = Servicio("Inactivo", null, esActivo: false);
        var deletedAt = Servicio("DeletedAt", null, esActivo: false);
        deletedAt.DeletedAt = DateTime.UtcNow;
        _context.AddRange(inactive, deletedAt);
        await _context.SaveChangesAsync();
        var handler = new GetServicioByIdHandler(_uow);

        (await handler.Handle(new GetServicioByIdQuery(inactive.Id, IncludeInactive: true), CancellationToken.None))!
            .Nombre.Should().Be("Inactivo");
        (await handler.Handle(new GetServicioByIdQuery(inactive.Id), CancellationToken.None)).Should().BeNull();
        (await handler.Handle(new GetServicioByIdQuery(deletedAt.Id, IncludeInactive: true), CancellationToken.None))
            .Should().BeNull();
    }

    [Fact]
    public async Task GetRelacionados_WithRadio_ReturnsNearestWithinRadius()
    {
        var categoriaId = Guid.NewGuid();
        var baseServicio = Servicio("Base", categoriaId, lat: -18.0, lng: -63.0);
        _context.AddRange(baseServicio,
            Servicio("Lejos", categoriaId, lat: -19.0, lng: -63.0),
            Servicio("Cerca", categoriaId, lat: -18.01, lng: -63.0),
            Servicio("Medio", categoriaId, lat: -18.1, lng: -63.0));
        await _context.SaveChangesAsync();

        var result = await new GetServiciosRelacionadosHandler(_uow).Handle(
            new GetServiciosRelacionadosQuery(baseServicio.Id, 4, 50), CancellationToken.None);

        result.Select(r => r.Nombre).Should().Equal("Cerca", "Medio");
    }

    [Fact]
    public async Task Create_SanitizesDescripcion_CreatesUbicacion_AndAssignsNewImageIds()
    {
        var imageId = Guid.NewGuid();
        var command = new CreateServicioCommand
        {
            Nombre = "Hostal", Slug = "hostal", Descripcion = "<p>x</p>",
            Imagenes = [new ServicioImagenInput(imageId, "u1", "p1", 1, true), new ServicioImagenInput(Guid.Empty, "u2", null, 0, false)],
        };

        var id = await new CreateServicioHandler(_uow, _sanitizer.Object).Handle(command, CancellationToken.None);

        var stored = await _context.Servicios.Include(s => s.Imagenes).SingleAsync(s => s.Id == id);
        stored.Descripcion.Should().Be("clean:<p>x</p>");
        stored.Imagenes.Select(i => i.Id).Should().NotContain(imageId).And.NotContain(Guid.Empty).And.HaveCount(2);
        var ubicacion = await _context.Ubicaciones.SingleAsync(u => u.Id == stored.UbicacionId);
        ubicacion.Nombre.Should().Be("Ubicación de Hostal");
    }

    [Fact]
    public async Task Create_DestacadoOverLimit_Throws()
    {
        _context.AddRange(Enumerable.Range(0, 4).Select(i => Servicio($"D{i}", null, esDestacado: true)));
        await _context.SaveChangesAsync();

        var act = () => new CreateServicioHandler(_uow, _sanitizer.Object).Handle(
            new CreateServicioCommand { Nombre = "Quinto", Slug = "q", EsDestacado = true }, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Límite de 4 servicios destacados alcanzado.");
    }

    [Fact]
    public async Task Update_Unknown_ReturnsFalse_AndReplacesImagesIgnoringCloudinaryFailures()
    {
        var servicio = Servicio("Old", null);
        servicio.Imagenes = [new ServicioImagen { Id = Guid.NewGuid(), Url = "o", PublicId = "old" }];
        _context.Add(servicio);
        await _context.SaveChangesAsync();
        _cloudinary.Setup(c => c.DeleteImageAsync("old")).ThrowsAsync(new HttpRequestException("down"));
        var handler = new UpdateServicioHandler(_uow, _sanitizer.Object, _cloudinary.Object, NullLogger<UpdateServicioHandler>.Instance);

        (await handler.Handle(new UpdateServicioCommand(Guid.NewGuid()) { Nombre = "X", Slug = "x" }, CancellationToken.None))
            .Should().BeFalse();
        (await handler.Handle(new UpdateServicioCommand(servicio.Id)
        {
            Nombre = "New", Slug = "new", Imagenes = [new ServicioImagenInput(Guid.Empty, "n", null, 0, true)],
        }, CancellationToken.None)).Should().BeTrue();

        _cloudinary.Verify(c => c.DeleteImageAsync("old"), Times.Once);
        var images = await _context.ServicioImagenes.IgnoreQueryFilters().Where(i => i.ServicioId == servicio.Id).ToListAsync();
        images.Should().HaveCount(2);
        images.Single(i => !i.IsDeleted).Url.Should().Be("n");
    }

    [Fact]
    public async Task DeleteAndRestore_SoftDeleteCascadesToImages_RestoreRestoresThem()
    {
        var servicio = Servicio("S", null);
        servicio.Imagenes = [new ServicioImagen { Id = Guid.NewGuid(), Url = "i", PublicId = "pid" }];
        _context.Add(servicio);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        (await new DeleteServicioHandler(_uow)
            .Handle(new DeleteServicioCommand(servicio.Id), CancellationToken.None)).Should().BeTrue();
        (await new GetServiciosEliminadosHandler(_uow).Handle(new GetServiciosEliminadosQuery(), CancellationToken.None))
            .Select(s => s.Id).Should().Equal(servicio.Id);

        (await new RestoreServicioHandler(_uow).Handle(new RestoreServicioCommand(servicio.Id), CancellationToken.None))
            .Should().BeTrue();
        (await new RestoreServicioHandler(_uow).Handle(new RestoreServicioCommand(servicio.Id), CancellationToken.None))
            .Should().BeFalse();
        (await _context.ServicioImagenes.IgnoreQueryFilters().SingleAsync()).IsDeleted.Should().BeFalse();
    }

    private static Servicio Servicio(string nombre, Guid? categoriaId, bool esActivo = true, bool esDestacado = false,
        double? lat = null, double? lng = null) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = nombre,
        Slug = $"s-{Guid.NewGuid():N}",
        CategoriaId = categoriaId,
        EsActivo = esActivo,
        EsDestacado = esDestacado,
        Latitud = lat,
        Longitud = lng,
    };
}
