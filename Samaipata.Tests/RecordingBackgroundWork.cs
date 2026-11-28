using Samaipata.Application.Interfaces;

namespace Samaipata.Tests;

/// <summary>
/// Handler-test double of <see cref="IBackgroundWork"/>: runs the work against the given service instances and keeps
/// the started tasks and operation names so tests can await and inspect them.
/// </summary>
internal sealed class RecordingBackgroundWork : IBackgroundWork
{
    private readonly object[] _services;
    private readonly List<Task> _started = new();

    public RecordingBackgroundWork(params object[] services) => _services = services;

    public List<string> Operations { get; } = new();

    /// <summary>Completes when every started piece of work has finished.</summary>
    public Task Completion
    {
        get
        {
            lock (_started) return Task.WhenAll(_started.ToArray());
        }
    }

    public Task Run<TService>(string operation, Func<TService, Task> work) where TService : notnull
    {
        var task = work(_services.OfType<TService>().Single());
        lock (_started)
        {
            Operations.Add(operation);
            _started.Add(task);
        }
        return task;
    }
}
