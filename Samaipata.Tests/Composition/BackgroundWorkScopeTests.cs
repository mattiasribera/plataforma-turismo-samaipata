using System.Collections.Concurrent;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Tests.Composition;

/// <summary>
/// Fire-and-forget work started by a request (road push alerts) must not run on the
/// request's scoped services: the tests hold the background work behind a gate, dispose the request scope, then let
/// it run. The work must still complete on live services, and a failure must be logged. The public search is a pure
/// read and starts no background work.
/// </summary>
public sealed class BackgroundWorkScopeTests : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly SamaipataApiFactory _factory = new();
    private readonly Gate _gate = new();
    private readonly ErrorLogSink _errors = new();

    public async ValueTask DisposeAsync()
    {
        _gate.Open();
        await _factory.DisposeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_StartsNoBackgroundWork_AndRecordsNothing(bool withHits)
    {
        var background = new CountingBackgroundWork();
        var app = Host(services =>
        {
            if (withHits)
            {
                services.RemoveAll<ISearchReadService>();
                services.AddSingleton<ISearchReadService, OneHitReader>();
            }
            services.RemoveAll<IBackgroundWork>();
            services.AddSingleton<IBackgroundWork>(background);
        });
        var term = $"zq{Guid.NewGuid():N}"[..14];

        // The search is a pure read: it is recorded only when the web reports a finished search
        // (POST /api/buscar/log, see SearchLogEndpointTests).
        await SendInDisposedScopeAsync(app, new SearchQuery(term, 10));

        background.Operations.Should().BeEmpty();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await db.BusquedasRegistradas.AnyAsync(b => b.Termino == term)).Should().BeFalse();
        (await db.BusquedasFallidas.AnyAsync(b => b.Termino == term)).Should().BeFalse();
    }

    [Fact]
    public async Task PutEstado_PushFailure_IsLogged()
    {
        var app = Host(services =>
        {
            services.RemoveAll<IPushNotificationService>();
            services.AddScoped<IPushNotificationService, ThrowingPush>();
        });

        await SendInDisposedScopeAsync(app,
            new UpdateEstadoCarreteraCommand(3, "Cerrado total", null, "Derrumbe", null, "jefe@test.bo", "JefeTransito"));
        _gate.Open();

        var error = await _errors.First.Task.WaitAsync(Timeout);
        error.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Be(ThrowingPush.Message);
    }

    [Fact]
    public async Task PutEstado_Push_RunsOnLiveServices_AfterTheRequestScopeIsDisposed()
    {
        var app = Host(PushServices);

        await SendInDisposedScopeAsync(app,
            new UpdateEstadoCarreteraCommand(3, "Cerrado total", null, "Derrumbe", null, "jefe@test.bo", "JefeTransito"));
        _gate.Open();

        var call = await _gate.Push.Task.WaitAsync(Timeout);
        call.Should().Be(new PushCall(NivelAlerta.Cerrado, "🔴 Carretera Cerrada", "Cerrado total", null, DisposedAtCall: false));
    }

    [Fact]
    public async Task PutTramos_Push_RunsOnLiveServices_AfterTheRequestScopeIsDisposed()
    {
        var app = Host(PushServices);
        var dto = new UpdateCarreteraTramosDto
        {
            Tramos = new() { new UpdateTramoEstadoDto { Zona = "cuevas-samaipata", NivelAlerta = 2, Mensaje = "Niebla" } }
        };

        await SendInDisposedScopeAsync(app, new UpdateCarreteraTramosCommand(dto, "jefe@test.bo", "JefeTransito"));
        _gate.Open();

        var call = await _gate.Push.Task.WaitAsync(Timeout);
        call.Should().Be(new PushCall(NivelAlerta.Precaucion, "🟡 Precaución en la Carretera", null, "cuevas-samaipata",
            DisposedAtCall: false));
    }

    private void PushServices(IServiceCollection services)
    {
        services.RemoveAll<IPushNotificationService>();
        services.AddScoped<IPushNotificationService, ScopeTrackingPush>();
    }

    private WebApplicationFactory<Program> Host(Action<IServiceCollection> configure) =>
        _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(_gate);
            services.AddSingleton<ILoggerProvider>(_errors);
            services.RemoveAll<ISearchReadService>();
            services.AddSingleton<ISearchReadService, NoHitsReader>();
            configure(services);
        }));

    /// <summary>Sends the request in its own scope and disposes it (as the end of an HTTP request does).</summary>
    private static async Task SendInDisposedScopeAsync<TResponse>(WebApplicationFactory<Program> app, IRequest<TResponse> request)
    {
        using var requestScope = app.Services.CreateScope();
        await requestScope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private sealed record PushCall(NivelAlerta Nivel, string Titulo, string? Cuerpo, string? Zona, bool DisposedAtCall);

    /// <summary>Holds background work until the request scope is gone, and reports what it observed.</summary>
    private sealed class Gate
    {
        private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Opened => _open.Task;

        public TaskCompletionSource<PushCall> Push { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open() => _open.TrySetResult();
    }

    private sealed class NoHitsReader : ISearchReadService
    {
        public Task<List<SearchHit>> FindAtractivosAsync(string q) => Task.FromResult(new List<SearchHit>());

        public Task<List<SearchHit>> FindServiciosAsync(string q) => Task.FromResult(new List<SearchHit>());
    }

    private sealed class OneHitReader : ISearchReadService
    {
        public Task<List<SearchHit>> FindAtractivosAsync(string q) =>
            Task.FromResult(new List<SearchHit> { new(Guid.NewGuid(), q, null, "hit") });

        public Task<List<SearchHit>> FindServiciosAsync(string q) => Task.FromResult(new List<SearchHit>());
    }

    /// <summary>Counts the background work a request starts, without running it.</summary>
    private sealed class CountingBackgroundWork : IBackgroundWork
    {
        public ConcurrentQueue<string> Operations { get; } = new();

        public Task Run<TService>(string operation, Func<TService, Task> work) where TService : notnull
        {
            Operations.Enqueue(operation);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingPush : IPushNotificationService
    {
        public const string Message = "push failed";

        private readonly Gate _gate;

        public ThrowingPush(Gate gate) => _gate = gate;

        public async Task<int> SendRoadAlertAsync(NivelAlerta nivel, string titulo, string? cuerpo, string? zona = null)
        {
            await _gate.Opened;
            throw new InvalidOperationException(Message);
        }

        public Task<int> SendTestNotificationAsync() => Task.FromResult(0);
    }

    private sealed class ScopeTrackingPush : IPushNotificationService, IDisposable
    {
        private readonly Gate _gate;
        private volatile bool _disposed;

        public ScopeTrackingPush(Gate gate) => _gate = gate;

        public async Task<int> SendRoadAlertAsync(NivelAlerta nivel, string titulo, string? cuerpo, string? zona = null)
        {
            await _gate.Opened;
            _gate.Push.TrySetResult(new PushCall(nivel, titulo, cuerpo, zona, _disposed));
            return 1;
        }

        public Task<int> SendTestNotificationAsync() => Task.FromResult(0);

        public void Dispose() => _disposed = true;
    }

    /// <summary>Captures the first error-level log entry carrying the background failure.</summary>
    private sealed class ErrorLogSink : ILoggerProvider
    {
        public TaskCompletionSource<Exception?> First { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ILogger CreateLogger(string categoryName) => new SinkLogger(this);

        public void Dispose()
        {
        }

        private sealed class SinkLogger : ILogger
        {
            private readonly ErrorLogSink _sink;

            public SinkLogger(ErrorLogSink sink) => _sink = sink;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error)
                    _sink.First.TrySetResult(exception);
            }
        }
    }
}
