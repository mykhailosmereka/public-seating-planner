namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>
/// A fact one module publishes for other modules to react to (ADR-0003). The record lives in the publisher's
/// <c>*.Contracts</c> project; derive it from <see cref="IntegrationEvent"/> to get both properties filled in.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>Unique id of this occurrence (UUIDv7). Handlers use it to stay idempotent.</summary>
    Guid EventId { get; }

    /// <summary>When it happened, in UTC.</summary>
    DateTimeOffset OccurredOn { get; }
}

/// <summary>Base record that sets <see cref="EventId"/> to a new UUIDv7 and <see cref="OccurredOn"/> to now (UTC).</summary>
public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();

    public DateTimeOffset OccurredOn { get; init; } = DateTimeOffset.UtcNow;
}
