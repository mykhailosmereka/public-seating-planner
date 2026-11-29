namespace SeatingPlanner.Shared.IntegrationEvents;

internal sealed class ChannelEventPublisher(IntegrationEventChannel channel) : IEventPublisher
{
    public ValueTask PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        return channel.Writer.WriteAsync(integrationEvent, cancellationToken);
    }
}
