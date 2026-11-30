using System.Collections.Concurrent;
using SeatingPlanner.Shared.IntegrationEvents;

namespace SeatingPlanner.Shared.Tests.IntegrationEvents;

internal sealed record SampleEvent(string Payload) : IntegrationEvent;

internal sealed record OtherEvent : IntegrationEvent;

/// <summary>Collects what the handlers received; one per service provider (singleton).</summary>
internal sealed class HandledEvents
{
    private readonly ConcurrentQueue<(string Handler, IIntegrationEvent Event, Guid Scope)> _handled = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource> _waiters = new();

    public IReadOnlyCollection<(string Handler, IIntegrationEvent Event, Guid Scope)> All => _handled;

    public void Add(string handler, IIntegrationEvent integrationEvent, Guid scope)
    {
        _handled.Enqueue((handler, integrationEvent, scope));

        foreach (var (count, waiter) in _waiters)
        {
            if (_handled.Count >= count)
            {
                waiter.TrySetResult();
            }
        }
    }

    /// <summary>Completes once at least <paramref name="count"/> events have been handled.</summary>
    public Task WaitForAsync(int count, CancellationToken cancellationToken)
    {
        var waiter = _waiters.GetOrAdd(count, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

        if (_handled.Count >= count)
        {
            waiter.TrySetResult();
        }

        return waiter.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }
}

/// <summary>Scoped service; a new id per DI scope.</summary>
internal sealed class ScopeMarker
{
    public Guid Id { get; } = Guid.NewGuid();
}

internal sealed class FirstSampleHandler(HandledEvents handled, ScopeMarker scope) : IIntegrationEventHandler<SampleEvent>
{
    public Task HandleAsync(SampleEvent integrationEvent, CancellationToken cancellationToken)
    {
        handled.Add(nameof(FirstSampleHandler), integrationEvent, scope.Id);
        return Task.CompletedTask;
    }
}

internal sealed class SecondSampleHandler(HandledEvents handled, ScopeMarker scope) : IIntegrationEventHandler<SampleEvent>
{
    public Task HandleAsync(SampleEvent integrationEvent, CancellationToken cancellationToken)
    {
        handled.Add(nameof(SecondSampleHandler), integrationEvent, scope.Id);
        return Task.CompletedTask;
    }
}

internal sealed class FailingSampleHandler : IIntegrationEventHandler<SampleEvent>
{
    public Task HandleAsync(SampleEvent integrationEvent, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Handler failure for test");
}

/// <summary>Blocks until cancelled, to check that stopping the host cancels a running handler.</summary>
internal sealed class BlockingSampleHandler(HandledEvents handled) : IIntegrationEventHandler<SampleEvent>
{
    public async Task HandleAsync(SampleEvent integrationEvent, CancellationToken cancellationToken)
    {
        handled.Add(nameof(BlockingSampleHandler), integrationEvent, Guid.Empty);
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
