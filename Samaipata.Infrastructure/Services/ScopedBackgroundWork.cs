using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Services;

/// <summary>
/// <see cref="IBackgroundWork"/> over <see cref="IServiceScopeFactory"/>: each piece of work runs on the thread pool
/// in a new DI scope (disposed when it ends), so it never touches a request scope that may already be disposed.
/// Exceptions are logged as errors instead of being lost in an unobserved task.
/// </summary>
public sealed class ScopedBackgroundWork : IBackgroundWork
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScopedBackgroundWork> _logger;

    public ScopedBackgroundWork(IServiceScopeFactory scopeFactory, ILogger<ScopedBackgroundWork> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task Run<TService>(string operation, Func<TService, Task> work) where TService : notnull =>
        Task.Run(async () =>
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await work(scope.ServiceProvider.GetRequiredService<TService>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background work failed: {Operation}", operation);
            }
        });
}
