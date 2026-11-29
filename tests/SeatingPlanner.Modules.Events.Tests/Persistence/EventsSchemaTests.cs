using SeatingPlanner.Modules.Events.Tests.Infrastructure;

namespace SeatingPlanner.Modules.Events.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class EventsSchemaTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Migrate_Always_CreatesNoAttendeesTable()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();

        // Act
        var tables = await database.GetTablesAsync();

        // Assert: attendees live in the Attendees module's own schema since the RemoveAttendees migration.
        tables.ShouldBe(["events.Events", "events.__EFMigrationsHistory"], ignoreOrder: true);
    }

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
}
