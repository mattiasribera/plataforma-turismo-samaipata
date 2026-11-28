namespace Samaipata.Application.Interfaces;

/// <summary>
/// Starts fire-and-forget work that must outlive the request that started it (push alerts). The work never uses the
/// caller's request-scoped services: it gets <typeparamref name="TService"/> from its own DI scope, and failures are
/// logged.
/// </summary>
public interface IBackgroundWork
{
    /// <summary>
    /// Queues <paramref name="work"/> on the thread pool and returns without waiting for it. The returned task
    /// completes when the work has finished and never faults; callers that must not be delayed discard it.
    /// </summary>
    /// <param name="operation">Short description used in the failure log.</param>
    /// <param name="work">The work, given a <typeparamref name="TService"/> resolved from a new scope.</param>
    Task Run<TService>(string operation, Func<TService, Task> work) where TService : notnull;
}
