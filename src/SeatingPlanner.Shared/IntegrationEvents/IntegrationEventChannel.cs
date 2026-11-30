using System.Threading.Channels;

namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>
/// The in-memory queue between <see cref="ChannelEventPublisher"/> and <see cref="IntegrationEventDispatcher"/>.
/// Events still in it are lost if the process stops (accepted risk until the outbox, ADR-0003).
/// </summary>
internal sealed class IntegrationEventChannel
{
    private readonly Channel<IIntegrationEvent> _channel =
        Channel.CreateUnbounded<IIntegrationEvent>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelWriter<IIntegrationEvent> Writer => _channel.Writer;

    public ChannelReader<IIntegrationEvent> Reader => _channel.Reader;
}
