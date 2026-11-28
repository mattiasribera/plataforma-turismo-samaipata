using Microsoft.EntityFrameworkCore;
using Moq;
using Samaipata.Application.Handlers;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;

namespace Samaipata.Tests;

public class AtractivoRepositoryIntegrationTests
{
    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        
        return new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
    }

    private async Task SeedDataAsync(ApplicationDbContext context)
    {
        var categoria = new Categoria
        {
            Id = Guid.NewGuid(),
            Nombre = "Naturaleza",
            Slug = "naturaleza",
            Tipo = "Atractivo",
            EsActiva = true,
            OrdenDisplay = 1
        };

        var ubicacion = new Ubicacion
        {
            Id = Guid.NewGuid(),
            Nombre = "Samaipata",
            Slug = "samaipata",
            Latitud = -18.1699,
            Longitud = -63.8670
        };

        context.Categorias.Add(categoria);
        context.Ubicaciones.Add(ubicacion);
        await context.SaveChangesAsync();

        var atractivo = new Atractivo
        {
            Id = Guid.NewGuid(),
            Nombre = "Cerro El Fuerte",
            Slug = "cerro-el-fuerte",
            Descripcion = "Sitio arqueológico precolombino",
            CategoriaId = categoria.Id,
            UbicacionId = ubicacion.Id,
            EsActivo = true,
        };

        var imagen = new AtractivoImagen
        {
            Id = Guid.NewGuid(),
            AtractivoId = atractivo.Id,
            Url = "https://example.com/image.jpg",
            EsPrincipal = true,
            Orden = 1
        };

        var etiqueta = new Etiqueta
        {
            Id = 1,
            Nombre = "Historia",
            Slug = "historia"
        };

        context.Etiquetas.Add(etiqueta);
        context.Atractivos.Add(atractivo);
        context.AtractivoImagenes.Add(imagen);

        var atractivoEtiqueta = new AtractivoEtiqueta
        {
            AtractivoId = atractivo.Id,
            EtiquetaId = etiqueta.Id
        };
        context.AtractivoEtiquetas.Add(atractivoEtiqueta);

        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetByIdWithIncludesAsync_ReturnsAtractivoWithRelations()
    {
        using var context = CreateContext();
        await SeedDataAsync(context);
        
        var repository = new AtractivoRepository(context);
        var atractivoId = context.Atractivos.First().Id;

        var resultado = await repository.GetByIdWithIncludesAsync(atractivoId);

        Assert.NotNull(resultado);
        Assert.Equal("Cerro El Fuerte", resultado.Nombre);
        Assert.NotNull(resultado.Categoria);
        Assert.Equal("Naturaleza", resultado.Categoria!.Nombre);
        Assert.NotNull(resultado.Ubicacion);
        Assert.Equal("Samaipata", resultado.Ubicacion!.Nombre);
        Assert.NotNull(resultado.Imagenes);
        Assert.Single(resultado.Imagenes);
        Assert.NotNull(resultado.AtractivoEtiquetas);
    }

    [Fact]
    public async Task GetBySlugAsync_ReturnsAtractivoWithRelations()
    {
        using var context = CreateContext();
        await SeedDataAsync(context);
        
        var repository = new AtractivoRepository(context);

        var resultado = await repository.GetBySlugAsync("cerro-el-fuerte");

        Assert.NotNull(resultado);
        Assert.Equal("Cerro El Fuerte", resultado.Nombre);
        Assert.NotNull(resultado.Categoria);
        Assert.NotNull(resultado.Ubicacion);
    }

    [Fact]
    public async Task GetAllWithIncludesAsync_ReturnsAtractivosWithRelations()
    {
        using var context = CreateContext();
        await SeedDataAsync(context);
        
        var repository = new AtractivoRepository(context);

        var resultados = await repository.GetAllWithIncludesAsync();

        Assert.NotEmpty(resultados);
        var primero = resultados.First();
        Assert.NotNull(primero.Categoria);
        Assert.NotNull(primero.Ubicacion);
        Assert.NotNull(primero.Imagenes);
    }

    [Fact]
    public async Task GetByCategoriaAsync_ReturnsFilteredAtractivos()
    {
        using var context = CreateContext();
        await SeedDataAsync(context);
        
        var repository = new AtractivoRepository(context);
        var categoriaId = context.Categorias.First().Id;

        var resultados = await repository.GetByCategoriaAsync(categoriaId);

        Assert.NotEmpty(resultados);
        Assert.All(resultados, a => Assert.Equal(categoriaId, a.CategoriaId));
    }

    [Fact]
    public async Task SearchAsync_FiltersByQuery()
    {
        using var context = CreateContext();
        await SeedDataAsync(context);
        
        var repository = new AtractivoRepository(context);

        var resultados = await repository.SearchAsync("Cerro");

        Assert.Single(resultados);
        Assert.Equal("Cerro El Fuerte", resultados.First().Nombre);
    }
}