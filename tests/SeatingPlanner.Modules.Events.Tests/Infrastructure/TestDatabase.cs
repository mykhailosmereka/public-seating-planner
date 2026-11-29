using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Persistence;

namespace SeatingPlanner.Modules.Events.Tests.Infrastructure;

/// <summary>
/// A per-test PostgreSQL database with the Events migrations applied.
/// Use a separate <see cref="EventsDbContext"/> for Arrange, Act and Assert so the
/// change tracker never hides what was really persisted.
/// </summary>
internal sealed class TestDatabase(string connectionString)
{
    private readonly string _connectionString = connectionString;

    public EventsDbContext CreateDbContext()
    {
        // Mirrors SeatingPlanner.Shared.Persistence.ModuleDbContextExtensions.AddModuleDbContext.
        var options = new DbContextOptionsBuilder<EventsDbContext>()
            .UseNpgsql(_connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, EventsDbContext.Schema))
            .Options;

        return new EventsDbContext(options);
    }

    public async Task MigrateAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task SeedAsync(params Event[] events)
    {
        await using var db = CreateDbContext();
        db.Events.AddRange(events);
        await db.SaveChangesAsync();
    }

    public async Task<Event[]> GetAllEventsAsync()
    {
        await using var db = CreateDbContext();
        return await db.Events.AsNoTracking().ToArrayAsync();
    }

    /// <summary>Every table in the database, as "schema.table".</summary>
    public Task<string[]> GetTablesAsync() =>
        QueryStringsAsync(
            """
            SELECT table_schema || '.' || table_name
            FROM information_schema.tables
            WHERE table_schema NOT IN ('pg_catalog', 'information_schema')
            """);

    /// <summary>Every foreign key constraint in the database, as "schema.table.constraint".</summary>
    public Task<string[]> GetForeignKeysAsync() =>
        QueryStringsAsync(
            """
            SELECT table_schema || '.' || table_name || '.' || constraint_name
            FROM information_schema.table_constraints
            WHERE constraint_type = 'FOREIGN KEY'
            """);

    private async Task<string[]> QueryStringsAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return [.. values];
    }
}
