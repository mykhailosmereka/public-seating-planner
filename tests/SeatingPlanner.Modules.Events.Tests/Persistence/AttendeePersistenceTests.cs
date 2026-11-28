using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Events.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class AttendeePersistenceTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset _createdOn = new(2026, 10, 1, 9, 30, 15, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DeleteEvent_WithAttendees_DeletesItsAttendeesOnly()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var gala = Event.Create("Charity Gala");
        var dinner = Event.Create("Annual Company Dinner");
        await database.SeedAsync(gala, dinner);
        var kept = Attendee.Create(dinner.Id, "Alan Turing", _createdOn);
        await database.SeedAsync(
            Attendee.Create(gala.Id, "Ada Lovelace", _createdOn),
            Attendee.Create(gala.Id, "Grace Hopper", _createdOn),
            kept);
        await using var db = database.CreateDbContext();

        // Act
        await db.Events.Where(e => e.Id == gala.Id).ExecuteDeleteAsync(CancellationToken);

        // Assert
        (await database.GetAllAttendeesAsync()).ShouldHaveSingleItem().Id.ShouldBe(kept.Id);
    }

    [Fact]
    public async Task SaveChanges_WithUnknownEventId_ThrowsDbUpdateException()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        db.Attendees.Add(Attendee.Create(Guid.CreateVersion7(), "Ada Lovelace", _createdOn));

        // Act
        var exception = await Record.ExceptionAsync(() => db.SaveChangesAsync(CancellationToken));

        // Assert
        exception.ShouldBeOfType<DbUpdateException>();
        (await database.GetAllAttendeesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task SaveChanges_WithAttendee_RoundTripsAllFieldsInUtc()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event);
        // Microsecond precision is what PostgreSQL timestamptz stores.
        var createdOn = _createdOn.AddTicks(1_234_560);
        var attendee = Attendee.Create(@event.Id, "Zoë Ångström", createdOn);
        await using var db = database.CreateDbContext();
        db.Attendees.Add(attendee);

        // Act
        await db.SaveChangesAsync(CancellationToken);

        // Assert
        var saved = (await database.GetAllAttendeesAsync()).ShouldHaveSingleItem();
        saved.Id.ShouldBe(attendee.Id);
        saved.EventId.ShouldBe(@event.Id);
        saved.FullName.ShouldBe("Zoë Ångström");
        saved.CreatedOn.ShouldBe(createdOn);
        saved.CreatedOn.Offset.ShouldBe(TimeSpan.Zero);
    }
}
