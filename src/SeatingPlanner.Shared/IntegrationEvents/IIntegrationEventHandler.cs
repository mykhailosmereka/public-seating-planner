using System.Diagnostics.CodeAnalysis;

namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>
/// Reacts to one integration event in the consuming module. Register it in the module's <c>Add{Name}Module</c>
/// with <see cref="IntegrationEventServiceCollectionExtensions.AddIntegrationEventHandler{TEvent, THandler}"/>.
/// </summary>
/// <remarks>
/// Must be idempotent: handling the same <see cref="IIntegrationEvent.EventId"/> twice has the same result as once,
/// so the planned outbox can deliver at least once without changing any handler.
/// </remarks>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Name fixed by ADR-0003; not a .NET event delegate.")]
public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
