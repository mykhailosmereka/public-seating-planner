using Microsoft.Extensions.DependencyInjection;

namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>One handler subscribed to one event type; created by <c>AddIntegrationEventHandler</c>.</summary>
internal sealed class IntegrationEventSubscription
{
    private readonly Func<IServiceProvider, IIntegrationEvent, CancellationToken, Task> _invoke;

    private IntegrationEventSubscription(
        Type eventType,
        Type handlerType,
        Func<IServiceProvider, IIntegrationEvent, CancellationToken, Task> invoke)
    {
        EventType = eventType;
        HandlerType = handlerType;
        _invoke = invoke;
    }

    public Type EventType { get; }

    public Type HandlerType { get; }

    public static IntegrationEventSubscription Create<TEvent, THandler>()
        where TEvent : IIntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent> =>
        new(
            typeof(TEvent),
            typeof(THandler),
            (services, integrationEvent, cancellationToken) =>
                services.GetRequiredService<THandler>().HandleAsync((TEvent)integrationEvent, cancellationToken));

    /// <summary>Resolves the handler from <paramref name="services"/> and runs it.</summary>
    public Task InvokeAsync(IServiceProvider services, IIntegrationEvent integrationEvent, CancellationToken cancellationToken) =>
        _invoke(services, integrationEvent, cancellationToken);
}
