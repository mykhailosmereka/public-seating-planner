using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Shared.Persistence;

namespace SeatingPlanner.Modules.Attendees.Persistence;

internal sealed class AttendeesDatabaseInitializer(AttendeesDbContext db) : IModuleDatabaseInitializer
{
    // The ids of the Events context's development seed events "Annual Company Dinner" and
    // "Smith & Jones Wedding". Copied, not referenced: modules never share internals. There is no
    // foreign key, so seeding works whether or not those events exist.
    private static readonly Guid _annualCompanyDinnerId = Guid.Parse("01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255");
    private static readonly Guid _smithJonesWeddingId = Guid.Parse("01a1ca7a-ae01-7e45-b80f-eea672ad52f0");

    // Listed in the order they were added (CreatedOn ascending), which deliberately differs from
    // alphabetical order. Includes diacritics, an apostrophe and a lower-case name.
    private static readonly string[] _annualCompanyDinnerAttendees =
    [
        "Oliver Bennett", "Zoë Ångström", "Amelia Clarke", "José Álvarez", "Harry Whitfield",
        "Łukasz Żółć", "Isla Thompson", "Nguyễn Văn An", "George Patel", "Siobhán O'Brien",
        "Mia Robinson", "Jack Morrison", "sam adams", "Ava Hughes", "Noah Fischer",
        "Émilie Dubois", "Leo Kowalski", "Grace Murphy", "Charlie Evans", "Søren Kierkegaard",
        "Freya Campbell", "Thomas Müller", "Ella Wright", "Björn Lindqvist", "Lily Walker",
        "Mateo Fernández", "Sophie Turner", "Arjun Sharma", "Chloe Edwards", "William Scott",
        "Hana Novák", "Ethan Price", "Ines Costa", "Daniel Green", "Yuki Tanaka",
        "Ruby Collins", "Oscar Lindgren", "Zara Ahmed", "Henry Baker", "Ana María Pérez",
        "Lucas Martin", "Evie Cooper", "Mohammed Al-Farsi", "Poppy Hall", "Finn O'Connor",
        "Chiara Romano", "Alfie Ward", "Matilda Brooks", "Dmytro Kovalenko", "Ivy Russell",
        "Samuel King", "Aoife Byrne", "Benjamin Lee", "Elif Yılmaz", "Jacob Stewart",
        "Maja Nowak", "Joshua Hill", "Florence Adams", "Kenji Watanabe", "Sienna Bell",
    ];

    private static readonly string[] _smithJonesWeddingAttendees =
    [
        "Rebecca Smith", "David Jones", "Margaret Smith", "Owen Jones", "Hannah Price",
    ];

    // Fixed UUID v7-shaped IDs and timestamps, so seeding is deterministic and idempotent.
    private static readonly DateTimeOffset _firstAttendeeAddedOn = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly (Guid Id, Guid EventId, string FullName, DateTimeOffset CreatedOn)[] _seedAttendees =
        _annualCompanyDinnerAttendees.Select(name => (EventId: _annualCompanyDinnerId, FullName: name))
            .Concat(_smithJonesWeddingAttendees.Select(name => (EventId: _smithJonesWeddingId, FullName: name)))
            .Select((attendee, index) => (
                Guid.Parse($"01a1ca7b-0000-7000-8000-{index + 1:D12}"),
                attendee.EventId,
                attendee.FullName,
                _firstAttendeeAddedOn.AddMinutes(433 * index)))
            .ToArray();

    public string ModuleName => "Attendees";

    public Task MigrateAsync(CancellationToken cancellationToken) =>
        db.Database.MigrateAsync(cancellationToken);

    /// <summary>Inserts any seed attendees that are missing; existing rows are left untouched.</summary>
    public async Task SeedDevelopmentDataAsync(CancellationToken cancellationToken)
    {
        var seedIds = _seedAttendees.Select(a => a.Id).ToArray();

        var existingIds = await db.Attendees
            .Where(a => seedIds.Contains(a.Id))
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        var missing = _seedAttendees
            .Where(a => !existingIds.Contains(a.Id))
            .Select(a => Attendee.Create(a.Id, a.EventId, a.FullName, a.CreatedOn))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        db.Attendees.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
    }
}
