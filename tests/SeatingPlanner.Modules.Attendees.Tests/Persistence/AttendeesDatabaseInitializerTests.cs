using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Modules.Attendees.Persistence;
using SeatingPlanner.Modules.Attendees.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Attendees.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class AttendeesDatabaseInitializerTests(PostgresFixture postgres)
{
    // Ids of the Events module's seed events "Annual Company Dinner" and "Smith & Jones Wedding".
    private static readonly Guid _annualCompanyDinnerId = Guid.Parse("01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255");
    private static readonly Guid _smithJonesWeddingId = Guid.Parse("01a1ca7a-ae01-7e45-b80f-eea672ad52f0");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SeedDevelopmentDataAsync_OnEmptyDatabase_SeedsAttendeesOfTheSeedEvents()
    {
        // Arrange: no Events schema at all, so seeding must not depend on it.
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        var initializer = new AttendeesDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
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
            await new AttendeesDatabaseInitializer(firstDb).SeedDevelopmentDataAsync(CancellationToken);
        }

        await using var db = database.CreateDbContext();
        var initializer = new AttendeesDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        (await database.GetAllAttendeesAsync()).Length.ShouldBe(65);
    }

    [Fact]
    public async Task SeedDevelopmentDataAsync_AfterOneSeedAttendeeWasDeleted_RestoresOnlyThatAttendee()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using (var seedDb = database.CreateDbContext())
        {
            await new AttendeesDatabaseInitializer(seedDb).SeedDevelopmentDataAsync(CancellationToken);
        }

        var before = await database.GetAllAttendeesAsync();
        var deleted = before[0];
        await using (var deleteDb = database.CreateDbContext())
        {
            await deleteDb.Attendees.Where(a => a.Id == deleted.Id).ExecuteDeleteAsync(CancellationToken);
        }

        await using var db = database.CreateDbContext();
        var initializer = new AttendeesDatabaseInitializer(db);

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
        var initializer = new AttendeesDatabaseInitializer(db);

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
