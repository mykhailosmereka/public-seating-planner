namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>Publishes integration events to every subscribed handler, in the background.</summary>
public interface IEventPublisher
{
    /// <summary>
    /// Queues the event for delivery and returns without waiting for the handlers.
    /// Call it only after the change the event describes has been saved (<c>SaveChangesAsync</c> succeeded).
    /// </summary>
    ValueTask PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent;
}
