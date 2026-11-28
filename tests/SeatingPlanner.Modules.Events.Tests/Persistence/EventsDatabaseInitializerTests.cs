using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Persistence;
using SeatingPlanner.Modules.Events.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Events.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class EventsDatabaseInitializerTests(PostgresFixture postgres)
{
    private static readonly Guid _annualCompanyDinnerId = Guid.Parse("01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255");
    private static readonly Guid _smithJonesWeddingId = Guid.Parse("01a1ca7a-ae01-7e45-b80f-eea672ad52f0");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SeedDevelopmentDataAsync_OnEmptyDatabase_SeedsEventsAndAttendees()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        (await database.GetAllEventsAsync()).Length.ShouldBe(5);
        var attendeesPerEvent = (await database.GetAllAttendeesAsync())
            .GroupBy(a => a.EventId)
            .ToDictionary(g => g.Key, g => g.Count());
        attendeesPerEvent.ShouldBe(new Dictionary<Guid, int>
        {
            [_annualCompanyDinnerId] = 60,
            [_smithJonesWeddingId] = 5,
        });
    }

    [Fact]
    public async Task SeedDevelopmentDataAsync_CalledTwice_DoesNotDuplicateRows()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using (var firstDb = database.CreateDbContext())
        {
            await new EventsDatabaseInitializer(firstDb).SeedDevelopmentDataAsync(CancellationToken);
        }

        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        (await database.GetAllEventsAsync()).Length.ShouldBe(5);
        (await database.GetAllAttendeesAsync()).Length.ShouldBe(65);
    }

    [Fact]
    public async Task SeedDevelopmentDataAsync_AfterOneSeedAttendeeWasDeleted_RestoresOnlyThatAttendee()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using (var seedDb = database.CreateDbContext())
        {
            await new EventsDatabaseInitializer(seedDb).SeedDevelopmentDataAsync(CancellationToken);
        }

        var before = await database.GetAllAttendeesAsync();
        var deleted = before[0];
        await using (var deleteDb = database.CreateDbContext())
        {
            await deleteDb.Attendees.Where(a => a.Id == deleted.Id).ExecuteDeleteAsync(CancellationToken);
        }

        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        var after = await database.GetAllAttendeesAsync();
        after.Select(a => a.Id).ShouldBe(before.Select(a => a.Id), ignoreOrder: true);
        after.Single(a => a.Id == deleted.Id).CreatedOn.ShouldBe(deleted.CreatedOn);
    }

    [Fact]
    public async Task SeedDevelopmentDataAsync_Always_SeedsValidAttendees()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        var attendees = await database.GetAllAttendeesAsync();
        attendees.ShouldAllBe(a =>
            !string.IsNullOrWhiteSpace(a.FullName)
            && a.FullName.Length <= Attendee.FullNameMaxLength
            && a.CreatedOn.Offset == TimeSpan.Zero);
        attendees.Select(a => a.CreatedOn).ShouldBeUnique();
    }
}
