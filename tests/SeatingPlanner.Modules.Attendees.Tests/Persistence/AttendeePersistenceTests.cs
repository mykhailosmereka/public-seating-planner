using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Modules.Attendees.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Attendees.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class AttendeePersistenceTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset _createdOn = new(2026, 10, 1, 9, 30, 15, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migrate_Always_CreatesNoForeignKeys()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();

        // Act
        var foreignKeys = await database.GetForeignKeysAsync();

        // Assert
        foreignKeys.ShouldBeEmpty();
    }

    [Fact]
    public async Task SaveChanges_WithEventIdThisModuleHasNeverSeen_SavesTheAttendee()
    {
        // Arrange: the event belongs to the Events context, so nothing here knows whether it exists.
        var database = await postgres.CreateDatabaseAsync();
        var attendee = Attendee.Create(Guid.CreateVersion7(), "Ada Lovelace", _createdOn);
        await using var db = database.CreateDbContext();
        db.Attendees.Add(attendee);

        // Act
        await db.SaveChangesAsync(CancellationToken);

        // Assert
        (await database.GetAllAttendeesAsync()).ShouldHaveSingleItem().Id.ShouldBe(attendee.Id);
    }

    [Fact]
    public async Task SaveChanges_WithAttendee_RoundTripsAllFieldsInUtc()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var eventId = Guid.CreateVersion7();
        // Microsecond precision is what PostgreSQL timestamptz stores.
        var createdOn = _createdOn.AddTicks(1_234_560);
        var attendee = Attendee.Create(eventId, "Zoë Ångström", createdOn);
        await using var db = database.CreateDbContext();
        db.Attendees.Add(attendee);

        // Act
        await db.SaveChangesAsync(CancellationToken);

        // Assert
        var saved = (await database.GetAllAttendeesAsync()).ShouldHaveSingleItem();
        saved.Id.ShouldBe(attendee.Id);
        saved.EventId.ShouldBe(eventId);
        saved.FullName.ShouldBe("Zoë Ångström");
        saved.CreatedOn.ShouldBe(createdOn);
        saved.CreatedOn.Offset.ShouldBe(TimeSpan.Zero);
    }
}
