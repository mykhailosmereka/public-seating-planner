namespace SeatingPlanner.Modules.Attendees.Domain;

/// <summary>
/// A person attending one event. The same person at two events is two attendees.
/// The event belongs to the Events context: <see cref="EventId"/> is only an id, with no foreign key.
/// </summary>
internal sealed class Attendee
{
    public const int FullNameMaxLength = 200;

    private Attendee()
    {
    }

    private Attendee(Guid id, Guid eventId, string fullName, DateTimeOffset createdOn)
    {
        Id = id;
        EventId = eventId;
        FullName = fullName;
        CreatedOn = createdOn;
    }

    public Guid Id { get; private set; }

    public Guid EventId { get; private set; }

    public string FullName { get; private set; } = null!;

    /// <summary>When the attendee was added, in UTC.</summary>
    public DateTimeOffset CreatedOn { get; private set; }

    public static Attendee Create(Guid eventId, string fullName, DateTimeOffset createdOn) =>
        Create(Guid.CreateVersion7(), eventId, fullName, createdOn);

    internal static Attendee Create(Guid id, Guid eventId, string fullName, DateTimeOffset createdOn)
    {
        if (eventId == Guid.Empty)
        {
            throw new ArgumentException("Event id must not be empty.", nameof(eventId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fullName.Length, FullNameMaxLength, nameof(fullName));

        // PostgreSQL timestamptz only accepts UTC values through Npgsql; fail here with a clearer error.
        if (createdOn.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("CreatedOn must be in UTC (offset zero).", nameof(createdOn));
        }

        return new Attendee(id, eventId, fullName, createdOn);
    }
}
