using System.Net;
using System.Text;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Application.Notifications;
using Samaipata.Infrastructure;
using Samaipata.Infrastructure.Security;
using Samaipata.Infrastructure.Services;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests;

/// <summary>
/// The ABC section sync writes the road status that the legacy <c>GET api/carretera</c> serves from
/// <see cref="IEstadoCarreteraCache"/>, so a committed sync must drop that cache, as the manual PUT estado does.
/// </summary>
public class AbcSyncWorkerCacheTests
{
    private const string AbcPayload = """[{"ruta":"0007","tramo":"SC13","estado":{"codigo_estado":"T"}}]""";

    [Fact]
    public async Task SincronizarTramos_CommittedChange_ClearsLegacyEstadoCache_AndPublishesInvalidation()
    {
        var (worker, provider, mediator) = CreateWorker(AbcPayload);
        var cache = provider.GetRequiredService<IEstadoCarreteraCache>();
        await cache.SetAsync(new EstadoCarreteraDto { MensajeDetalle = "stale" }, TimeSpan.FromSeconds(30));

        await worker.SincronizarTramosAsync(CancellationToken.None);

        (await cache.GetAsync()).Should().BeNull();
        mediator.Verify(m => m.Publish(It.IsAny<CarreteraCacheInvalidatedNotification>(), It.IsAny<CancellationToken>()),
            Times.Once);
        using var scope = provider.CreateScope();
        var estado = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().EstadoCarretera.SingleAsync();
        estado.ActualizadoPor.Should().Be("ABC-Sync");
        estado.TramosJson.Should().Contain("cuevas-samaipata");
    }

    [Fact]
    public async Task SincronizarTramos_NoChange_KeepsLegacyEstadoCache()
    {
        var (worker, provider, mediator) = CreateWorker(AbcPayload);
        await worker.SincronizarTramosAsync(CancellationToken.None);
        var cache = provider.GetRequiredService<IEstadoCarreteraCache>();
        await cache.SetAsync(new EstadoCarreteraDto { MensajeDetalle = "fresh" }, TimeSpan.FromSeconds(30));
        mediator.Invocations.Clear();

        await worker.SincronizarTramosAsync(CancellationToken.None);

        (await cache.GetAsync())!.MensajeDetalle.Should().Be("fresh");
        mediator.Invocations.Should().BeEmpty();
    }

    private static (AbcSyncWorker Worker, ServiceProvider Provider, Mock<IMediator> Mediator) CreateWorker(string abcBody)
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();
        services.AddSingleton<ICurrentUser>(AnonymousCurrentUser.Instance);
        services.AddDbContext<ApplicationDbContext>(o => o
            .UseInMemoryDatabase(databaseName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddSingleton<IDistributedCache>(
            new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
        services.AddSingleton<IEstadoCarreteraCache, EstadoCarreteraCache>();
        var provider = services.BuildServiceProvider();

        var httpFactory = new Mock<IHttpClientFactory>();
        httpFactory.Setup(f => f.CreateClient("AbcApi")).Returns(() =>
            new HttpClient(new StubHandler(abcBody)) { BaseAddress = new Uri("https://abc.test/api/v1/") });
        var mediator = new Mock<IMediator>();

        var worker = new AbcSyncWorker(NullLogger<AbcSyncWorker>.Instance, httpFactory.Object,
            provider.GetRequiredService<IServiceScopeFactory>(), mediator.Object, new AbcSyncStatus());
        return (worker, provider, mediator);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _body;

        public StubHandler(string body) => _body = body;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            });
    }
}
