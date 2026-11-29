
namespace SeatingPlanner.Modules.Attendees.Tests.Infrastructure;

/// <summary>
/// Put database-backed test classes in this collection: <c>[Collection(PostgresCollection.Name)]</c>.
/// Pure unit tests (e.g. domain) stay outside it, so they run without a database.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}

internal static class PostgresFixtureExtensions
{
    /// <summary>Creates a fresh database with the Attendees migrations applied, for a single test.</summary>
    public static async Task<TestDatabase> CreateDatabaseAsync(this PostgresFixture postgres)
    {
        var database = new TestDatabase(postgres.NewDatabaseConnectionString());
        await database.MigrateAsync();
        return database;
    }
}
