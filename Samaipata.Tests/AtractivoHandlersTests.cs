using System.Linq.Expressions;
using Xunit;
using Moq;
using MediatR;
using FluentAssertions;
using AutoMapper;
using Samaipata.Application.Commands;
using Samaipata.Application.Handlers;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Application.Interfaces;

namespace Samaipata.Tests;

public class AtractivoHandlersTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<ITranslationHelperService> _translationServiceMock;

    public AtractivoHandlersTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _mapperMock = new Mock<IMapper>();
        _translationServiceMock = new Mock<ITranslationHelperService>();
    }

    [Fact]
    public async Task GetAllAtractivosQuery_ReturnsListOfAtractivos()
    {
        var atractivos = new List<Atractivo>
        {
            new Atractivo { Id = Guid.NewGuid(), Nombre = "El Fuerte", Slug = "el-fuerte", EsActivo = true },
            new Atractivo { Id = Guid.NewGuid(), Nombre = "Cascada Azul", Slug = "cascada-azul", EsActivo = true }
        };

        var dtos = new List<AtractivoResponseDto>
        {
            new AtractivoResponseDto { Id = atractivos[0].Id, Nombre = "El Fuerte", Slug = "el-fuerte" },
            new AtractivoResponseDto { Id = atractivos[1].Id, Nombre = "Cascada Azul", Slug = "cascada-azul" }
        };

        _unitOfWorkMock.Setup(x => x.Atractivos.GetAllWithIncludesAsync())
            .ReturnsAsync(atractivos);
        
        _mapperMock.Setup(x => x.Map<List<AtractivoResponseDto>>(atractivos))
            .Returns(dtos);

        _translationServiceMock.Setup(x => x.GetTranslationsBatchAsync(It.IsAny<IEnumerable<Guid>>(), "Atractivos", "es"))
            .ReturnsAsync(new Dictionary<Guid, Dictionary<string, string>>());

        var handler = new GetAllAtractivosHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object,
            _translationServiceMock.Object);

        var result = await handler.Handle(new GetAllAtractivosQuery("es"), CancellationToken.None);

        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].Nombre.Should().Be("El Fuerte");
    }

    [Fact]
    public async Task GetAtractivoByIdQuery_ReturnsAtractivo_WhenExists()
    {
        var atractivoId = Guid.NewGuid();
        var atractivo = new Atractivo { Id = atractivoId, Nombre = "El Fuerte", Slug = "el-fuerte", EsActivo = true };
        var dto = new AtractivoResponseDto { Id = atractivoId, Nombre = "El Fuerte", Slug = "el-fuerte" };

        _unitOfWorkMock.Setup(x => x.Atractivos.GetByIdWithIncludesAsync(atractivoId))
            .ReturnsAsync(atractivo);
        
        _mapperMock.Setup(x => x.Map<AtractivoResponseDto>(atractivo))
            .Returns(dto);

        _translationServiceMock.Setup(x => x.ApplyTranslationsAsync(It.IsAny<AtractivoResponseDto>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var handler = new GetAtractivoByIdHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object,
            _translationServiceMock.Object);

        var result = await handler.Handle(new GetAtractivoByIdQuery(atractivoId, "es"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Nombre.Should().Be("El Fuerte");
    }

    [Fact]
    public async Task GetAtractivoByIdQuery_ReturnsNull_WhenNotExists()
    {
        var atractivoId = Guid.NewGuid();

        _unitOfWorkMock.Setup(x => x.Atractivos.GetByIdWithIncludesAsync(atractivoId))
            .ReturnsAsync((Atractivo?)null);

        var handler = new GetAtractivoByIdHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object,
            _translationServiceMock.Object);

        var result = await handler.Handle(new GetAtractivoByIdQuery(atractivoId, "es"), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAtractivoBySlugQuery_ReturnsAtractivo_WhenSlugExists()
    {
        var slug = "el-fuerte";
        var atractivo = new Atractivo { Id = Guid.NewGuid(), Nombre = "El Fuerte", Slug = slug, EsActivo = true };
        var dto = new AtractivoResponseDto { Id = atractivo.Id, Nombre = "El Fuerte", Slug = slug };

        _unitOfWorkMock.Setup(x => x.Atractivos.GetBySlugAsync(slug))
            .ReturnsAsync(atractivo);
        
        _mapperMock.Setup(x => x.Map<AtractivoResponseDto>(atractivo))
            .Returns(dto);

        _translationServiceMock.Setup(x => x.ApplyTranslationsAsync(It.IsAny<AtractivoResponseDto>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var handler = new GetAtractivoBySlugHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object,
            _translationServiceMock.Object);

        var result = await handler.Handle(new GetAtractivoBySlugQuery(slug, "es"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Slug.Should().Be(slug);
    }

    [Fact]
    public async Task DeleteAtractivoCommand_ReturnsTrue_WhenDeleted()
    {
        var atractivoId = Guid.NewGuid();
        var atractivo = new Atractivo { Id = atractivoId, Nombre = "El Fuerte", Slug = "el-fuerte" };

        _unitOfWorkMock.Setup(x => x.Atractivos.GetByIdAsync(atractivoId))
            .ReturnsAsync(atractivo);

        _unitOfWorkMock.Setup(x => x.Atractivos.DeleteAsync(atractivoId))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new DeleteAtractivoHandler(_unitOfWorkMock.Object);

        var result = await handler.Handle(new DeleteAtractivoCommand(atractivoId), CancellationToken.None);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAtractivoCommand_ReturnsFalse_WhenNotFound()
    {
        var atractivoId = Guid.NewGuid();

        _unitOfWorkMock.Setup(x => x.Atractivos.GetByIdAsync(atractivoId))
            .ReturnsAsync((Atractivo?)null);

        var handler = new DeleteAtractivoHandler(_unitOfWorkMock.Object);

        var result = await handler.Handle(new DeleteAtractivoCommand(atractivoId), CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetAtractivosByCategoriaQuery_ReturnsAtractivos()
    {
        var categoriaSlug = "naturaleza";
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Naturaleza", Slug = categoriaSlug };
        
        var atractivos = new List<Atractivo>
        {
            new Atractivo { Id = Guid.NewGuid(), Nombre = "Cascada", CategoriaId = categoria.Id },
            new Atractivo { Id = Guid.NewGuid(), Nombre = "Senderos", CategoriaId = categoria.Id }
        };

        var dtos = new List<AtractivoResponseDto>
        {
            new AtractivoResponseDto { Id = atractivos[0].Id, Nombre = "Cascada" },
            new AtractivoResponseDto { Id = atractivos[1].Id, Nombre = "Senderos" }
        };

        _unitOfWorkMock.Setup(x => x.Categorias.GetByNombreAsync(categoriaSlug))
            .ReturnsAsync(categoria);

        _unitOfWorkMock.Setup(x => x.Atractivos.GetByCategoriaAsync(categoria.Id))
            .ReturnsAsync(atractivos);

        _mapperMock.Setup(x => x.Map<List<AtractivoResponseDto>>(atractivos))
            .Returns(dtos);

        var handler = new GetAtractivosByCategoriaHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object);

        var result = await handler.Handle(new GetAtractivosByCategoriaQuery(categoriaSlug), CancellationToken.None);

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAtractivosByCategoriaQuery_ReturnsEmpty_WhenCategoriaNotFound()
    {
        var categoriaSlug = "no-existe";

        _unitOfWorkMock.Setup(x => x.Categorias.GetByNombreAsync(categoriaSlug))
            .ReturnsAsync((Categoria?)null);

        var handler = new GetAtractivosByCategoriaHandler(
            _unitOfWorkMock.Object,
            _mapperMock.Object);

        var result = await handler.Handle(new GetAtractivosByCategoriaQuery(categoriaSlug), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task RestoreAtractivoCommand_RestoresDeletedAtractivo()
    {
        var atractivoId = Guid.NewGuid();
        var atractivo = new Atractivo { Id = atractivoId, Nombre = "Eliminado", IsDeleted = true, DeletedAt = DateTime.UtcNow };

        _unitOfWorkMock.Setup(x => x.Atractivos.FindIgnoringFiltersAsync(It.IsAny<Expression<Func<Atractivo, bool>>>()))
            .ReturnsAsync(new List<Atractivo> { atractivo });

        _unitOfWorkMock.Setup(x => x.Atractivos.UpdateAsync(It.IsAny<Atractivo>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new RestoreAtractivoHandler(_unitOfWorkMock.Object);

        var result = await handler.Handle(new RestoreAtractivoCommand(atractivoId), CancellationToken.None);

        result.Should().BeTrue();
        atractivo.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task RestoreAtractivoCommand_ReturnsFalse_WhenNotDeleted()
    {
        var atractivoId = Guid.NewGuid();
        var atractivo = new Atractivo { Id = atractivoId, Nombre = "Activo", IsDeleted = false };

        _unitOfWorkMock.Setup(x => x.Atractivos.FindIgnoringFiltersAsync(It.IsAny<Expression<Func<Atractivo, bool>>>()))
            .ReturnsAsync(new List<Atractivo> { atractivo });

        var handler = new RestoreAtractivoHandler(_unitOfWorkMock.Object);

        var result = await handler.Handle(new RestoreAtractivoCommand(atractivoId), CancellationToken.None);

        result.Should().BeFalse();
    }
}