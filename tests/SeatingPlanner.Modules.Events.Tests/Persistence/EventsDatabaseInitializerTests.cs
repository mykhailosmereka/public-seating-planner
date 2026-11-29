using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Persistence;
using SeatingPlanner.Modules.Events.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Events.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class EventsDatabaseInitializerTests(PostgresFixture postgres)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SeedDevelopmentDataAsync_OnEmptyDatabase_SeedsEvents()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        (await database.GetAllEventsAsync()).Select(e => e.Name).ShouldBe(
        [
            "Annual Company Dinner", "Smith & Jones Wedding", "Tech Conference 2026", "Charity Gala", "Graduation Ceremony",
        ], ignoreOrder: true);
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
    }

    [Fact]
    public async Task SeedDevelopmentDataAsync_AfterOneSeedEventWasDeleted_RestoresOnlyThatEvent()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using (var seedDb = database.CreateDbContext())
        {
            await new EventsDatabaseInitializer(seedDb).SeedDevelopmentDataAsync(CancellationToken);
        }

        var before = await database.GetAllEventsAsync();
        var deleted = before[0];
        await using (var deleteDb = database.CreateDbContext())
        {
            await deleteDb.Events.Where(e => e.Id == deleted.Id).ExecuteDeleteAsync(CancellationToken);
        }

        await using var db = database.CreateDbContext();
        var initializer = new EventsDatabaseInitializer(db);

        // Act
        await initializer.SeedDevelopmentDataAsync(CancellationToken);

        // Assert
        var after = await database.GetAllEventsAsync();
        after.Select(e => e.Id).ShouldBe(before.Select(e => e.Id), ignoreOrder: true);
        after.Single(e => e.Id == deleted.Id).Name.ShouldBe(deleted.Name);
    }
}
