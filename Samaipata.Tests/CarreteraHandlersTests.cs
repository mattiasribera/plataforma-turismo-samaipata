using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Samaipata.API.Controllers;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Handlers;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Application.Notifications;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Repositories;
using Samaipata.Infrastructure.Security;
using Samaipata.Infrastructure.Services;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests;

/// <summary>
/// Carretera vertical: road status handlers over the real EF repository (InMemory) and the real cache adapters,
/// the ABC sync status adapter, and the controllers' dependency surface.
/// </summary>
public class CarreteraHandlersTests
{
    private sealed record Fixture(
        ApplicationDbContext Context,
        IUnitOfWork Uow,
        IEstadoCarreteraCache EstadoCache,
        ICarreteraSummaryCache SummaryCache,
        Mock<IPublisher> Publisher,
        Mock<IPushNotificationService> Push);

    private static async Task<Fixture> CreateAsync(EstadoCarretera? seed)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options, AnonymousCurrentUser.Instance);
        if (seed is not null)
        {
            context.EstadoCarretera.Add(seed);
            await context.SaveChangesAsync();
        }

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.EstadoCarretera).Returns(new EstadoCarreteraRepository(context));
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => context.SaveChangesAsync(ct));

        return new Fixture(
            context,
            uow.Object,
            new EstadoCarreteraCache(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            new CarreteraSummaryCache(new MemoryCache(new MemoryCacheOptions())),
            new Mock<IPublisher>(),
            new Mock<IPushNotificationService>());
    }

    private static EstadoCarretera Seed() => new()
    {
        Id = 1,
        NivelAlerta = NivelAlerta.Cerrado,
        MensajeDetalle = "Cerrado",
        TramosJson = "{\"sc-la-guardia\":{\"NivelAlerta\":3,\"Mensaje\":\"Derrumbe\"}}"
    };

    private static async Task SetNivelAsync(ApplicationDbContext context, NivelAlerta nivel)
    {
        (await context.EstadoCarretera.SingleAsync()).NivelAlerta = nivel;
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task Repository_EmptyTable_CreatesAndSavesTheDefaultRow()
    {
        var f = await CreateAsync(null);

        var estado = await f.Uow.EstadoCarretera.GetOrCreateAsync();

        estado.Id.Should().Be(1);
        estado.NivelAlerta.Should().Be(NivelAlerta.Libre);
        f.Context.ChangeTracker.Clear();
        (await f.Context.EstadoCarretera.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetEstado_IsServedFromTheDistributedCacheUntilRemoved()
    {
        var f = await CreateAsync(Seed());
        var handler = new GetEstadoCarreteraHandler(f.Uow, f.EstadoCache);

        (await handler.Handle(new GetEstadoCarreteraQuery(), default)).NivelAlerta.Should().Be(NivelAlerta.Cerrado);
        await SetNivelAsync(f.Context, NivelAlerta.Libre);
        (await handler.Handle(new GetEstadoCarreteraQuery(), default)).NivelAlerta.Should().Be(NivelAlerta.Cerrado);

        await f.EstadoCache.RemoveAsync();
        (await handler.Handle(new GetEstadoCarreteraQuery(), default)).NivelAlerta.Should().Be(NivelAlerta.Libre);
    }

    [Fact]
    public async Task Summary_IsCachedAndMapsTheStatus()
    {
        var f = await CreateAsync(Seed());
        var handler = new GetCarreteraSummaryHandler(f.Uow, f.SummaryCache);

        var first = await handler.Handle(new GetCarreteraSummaryQuery(), default);
        await SetNivelAsync(f.Context, NivelAlerta.Libre);
        var second = await handler.Handle(new GetCarreteraSummaryQuery(), default);

        first.Status.Should().Be("Cerrado");
        second.Should().BeSameAs(first);
    }

    [Theory]
    [InlineData(3, "Cerrado")]
    [InlineData(2, "Precaución")]
    [InlineData(1, "Libre")]
    [InlineData(0, "Libre")]
    [InlineData(7, "Libre")]
    public void ToStatus_MapsLevels(int nivel, string status) =>
        CarreteraMapping.ToStatus(nivel).Should().Be(status);

    [Fact]
    public async Task UpdateEstado_SavesClearsTheCachePublishesInvalidationAndPushes()
    {
        var f = await CreateAsync(Seed());
        await new GetEstadoCarreteraHandler(f.Uow, f.EstadoCache).Handle(new GetEstadoCarreteraQuery(), default);
        var handler = new UpdateEstadoCarreteraHandler(
            f.Uow, f.EstadoCache, new RecordingBackgroundWork(f.Push.Object), f.Publisher.Object, NullLogger<UpdateEstadoCarreteraHandler>.Instance);

        var result = await handler.Handle(
            new UpdateEstadoCarreteraCommand(3, "Cerrado total", null, "Derrumbe", null, "jefe@test.bo", "JefeTransito"), default);

        result.NivelAlerta.Should().Be(NivelAlerta.Cerrado);
        result.TramosJson.Should().Be(Seed().TramosJson);
        (await f.EstadoCache.GetAsync()).Should().BeNull();
        f.Publisher.Verify(p => p.Publish(It.Is<CarreteraCacheInvalidatedNotification>(n => n.CacheKey == "carretera-summary"),
            It.IsAny<CancellationToken>()), Times.Once);
        await WaitForAsync(() => f.Push.Invocations.Count > 0);
        f.Push.Verify(p => p.SendRoadAlertAsync(NivelAlerta.Cerrado, "🔴 Carretera Cerrada", "Cerrado total", null), Times.Once);
    }

    [Fact]
    public async Task UpdateTramos_EmptyListWithoutStoredTramos_ThrowsBeforeSaving()
    {
        var seed = Seed();
        seed.TramosJson = null;
        var f = await CreateAsync(seed);
        var handler = new UpdateCarreteraTramosHandler(
            f.Uow, f.EstadoCache, new RecordingBackgroundWork(f.Push.Object), f.Publisher.Object, NullLogger<UpdateCarreteraTramosHandler>.Instance);

        var act = () => handler.Handle(new UpdateCarreteraTramosCommand(new UpdateCarreteraTramosDto(), "a@b", null), default);

        await act.Should().ThrowAsync<InvalidOperationException>();
        f.Publisher.Invocations.Should().BeEmpty();
        f.Context.ChangeTracker.Clear();
        (await f.Context.EstadoCarretera.SingleAsync()).TieneOverrideManual.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateTramos_PublishesInvalidation()
    {
        var f = await CreateAsync(Seed());
        var handler = new UpdateCarreteraTramosHandler(
            f.Uow, f.EstadoCache, new RecordingBackgroundWork(f.Push.Object), f.Publisher.Object, NullLogger<UpdateCarreteraTramosHandler>.Instance);
        var dto = new UpdateCarreteraTramosDto
        {
            Tramos = new() { new UpdateTramoEstadoDto { Zona = "sc-la-guardia", NivelAlerta = 1 } }
        };

        var result = await handler.Handle(new UpdateCarreteraTramosCommand(dto, "a@b", null), default);

        result.NivelAlertaGeneral.Should().Be(1);
        f.Publisher.Verify(p => p.Publish(It.IsAny<CarreteraCacheInvalidatedNotification>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void AbcSyncStatusReader_CopiesTheWorkerSnapshot()
    {
        var status = new AbcSyncStatus();
        status.RecordFailure(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), "ABC respondió HTTP 500");
        status.SetNextAttempt(new DateTime(2026, 1, 1, 0, 30, 0, DateTimeKind.Utc));

        new AbcSyncStatusReader(status).GetSnapshot().Should().Be(new AbcSyncStatusDto(
            false, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, "ABC respondió HTTP 500", 1,
            new DateTime(2026, 1, 1, 0, 30, 0, DateTimeKind.Utc)));
    }

    [Theory]
    [InlineData(typeof(CarreteraController))]
    [InlineData(typeof(CarreteraV1Controller))]
    public void Controllers_DependOnlyOnSenderValidatorsAndLogger(Type controller)
    {
        var parameters = controller.GetConstructors().Single().GetParameters().Select(p => p.ParameterType);

        parameters.Should().OnlyContain(t =>
            t == typeof(ISender) ||
            t == typeof(IValidator<Samaipata.API.DTOs.UpdateEstadoCarreteraDto>) ||
            t == typeof(IValidator<Samaipata.Application.DTOs.UpdateCarreteraTramosDto>) ||
            (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ILogger<>)));
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
            await Task.Delay(20);
    }
}
