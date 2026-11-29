using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Modules.Attendees.Persistence;

namespace SeatingPlanner.Modules.Attendees.Tests.Infrastructure;

/// <summary>
/// A per-test PostgreSQL database with only the Attendees migrations applied (no Events schema),
/// so the tests prove the module works without another module's tables.
/// Use a separate <see cref="AttendeesDbContext"/> for Arrange, Act and Assert so the
/// change tracker never hides what was really persisted.
/// </summary>
internal sealed class TestDatabase(string connectionString)
{
    private readonly string _connectionString = connectionString;

    public AttendeesDbContext CreateDbContext()
    {
        // Mirrors SeatingPlanner.Shared.Persistence.ModuleDbContextExtensions.AddModuleDbContext.
        var options = new DbContextOptionsBuilder<AttendeesDbContext>()
            .UseNpgsql(_connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, AttendeesDbContext.Schema))
            .Options;

        return new AttendeesDbContext(options);
    }

    public async Task MigrateAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task SeedAsync(params Attendee[] attendees)
    {
        await using var db = CreateDbContext();
        db.Attendees.AddRange(attendees);
        await db.SaveChangesAsync();
    }

    public async Task<Attendee[]> GetAllAttendeesAsync()
    {
        await using var db = CreateDbContext();
        return await db.Attendees.AsNoTracking().ToArrayAsync();
    }

    /// <summary>Names of every foreign key constraint in the database, as "schema.table.constraint".</summary>
    public async Task<string[]> GetForeignKeysAsync()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT table_schema || '.' || table_name || '.' || constraint_name
            FROM information_schema.table_constraints
            WHERE constraint_type = 'FOREIGN KEY'
            """,
            connection);

        var foreignKeys = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            foreignKeys.Add(reader.GetString(0));
        }

        return [.. foreignKeys];
    }
}
