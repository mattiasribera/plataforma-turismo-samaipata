using System.Collections.Concurrent;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Samaipata.Infrastructure.Services;

namespace Samaipata.Tests.Infrastructure;

/// <summary>
/// <see cref="ScopedBackgroundWork"/>: the work runs off the caller, in a new DI scope (not the caller's, which may
/// already be disposed), and its failures are logged rather than lost.
/// </summary>
public class ScopedBackgroundWorkTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Run_ResolvesTheServiceFromItsOwnScope_AndDisposesThatScopeAfterwards()
    {
        using var provider = new ServiceCollection().AddScoped<Probe>().BuildServiceProvider();
        Probe requestProbe;
        using (var requestScope = provider.CreateScope())
            requestProbe = requestScope.ServiceProvider.GetRequiredService<Probe>();
        var (runner, _) = Create(provider);
        Probe? used = null;
        var disposedWhileRunning = true;

        await runner.Run<Probe>("probe", probe =>
        {
            used = probe;
            disposedWhileRunning = probe.Disposed;
            return Task.CompletedTask;
        }).WaitAsync(Timeout);

        requestProbe.Disposed.Should().BeTrue();
        used.Should().NotBeNull().And.NotBeSameAs(requestProbe);
        disposedWhileRunning.Should().BeFalse();
        used!.Disposed.Should().BeTrue();
    }

    [Fact]
    public async Task Run_ReturnsBeforeTheWorkFinishes()
    {
        using var provider = new ServiceCollection().AddScoped<Probe>().BuildServiceProvider();
        var (runner, _) = Create(provider);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var running = runner.Run<Probe>("slow", _ => release.Task);

        running.IsCompleted.Should().BeFalse();
        release.SetResult();
        await running.WaitAsync(Timeout);
    }

    [Fact]
    public async Task Run_WorkThrows_LogsTheErrorWithTheOperation_AndCompletesWithoutFaulting()
    {
        using var provider = new ServiceCollection().AddScoped<Probe>().BuildServiceProvider();
        var (runner, logs) = Create(provider);
        var failure = new InvalidOperationException("boom");

        var act = () => runner.Run<Probe>("send push", _ => throw failure).WaitAsync(Timeout);

        await act.Should().NotThrowAsync();
        logs.Entries.Should().ContainSingle().Which.Should().Be(
            (LogLevel.Error, "Background work failed: send push", (Exception?)failure));
    }

    [Fact]
    public async Task Run_UnresolvableService_IsLogged()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var (runner, logs) = Create(provider);

        await runner.Run<Probe>("missing", _ => Task.CompletedTask).WaitAsync(Timeout);

        logs.Entries.Should().ContainSingle().Which.Exception.Should().BeOfType<InvalidOperationException>();
    }

    private static (ScopedBackgroundWork Runner, ListLogger Logs) Create(IServiceProvider provider)
    {
        var logs = new ListLogger();
        return (new ScopedBackgroundWork(provider.GetRequiredService<IServiceScopeFactory>(), logs), logs);
    }

    private sealed class Probe : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    private sealed class ListLogger : ILogger<ScopedBackgroundWork>
    {
        public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Enqueue((logLevel, formatter(state, exception), exception));
    }
}
