using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Shared.Persistence;

namespace SeatingPlanner.Modules.Events.Persistence;

internal sealed class EventsDatabaseInitializer(EventsDbContext db) : IModuleDatabaseInitializer
{
    // Fixed UUID v7 IDs so local URLs and .http requests stay stable across database resets.
    private static readonly (Guid Id, string Name)[] _seedEvents =
    [
        (Guid.Parse("01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255"), "Annual Company Dinner"),
        (Guid.Parse("01a1ca7a-ae01-7e45-b80f-eea672ad52f0"), "Smith & Jones Wedding"),
        (Guid.Parse("01a1ca7a-ae02-7f97-9a5c-9696a0710383"), "Tech Conference 2026"),
        (Guid.Parse("01a1ca7a-ae03-72b1-9141-826c4dc0602c"), "Charity Gala"),
        (Guid.Parse("01a1ca7a-ae04-7a6a-aa79-1c5081258520"), "Graduation Ceremony"),
    ];

    private static readonly Guid _annualCompanyDinnerId = _seedEvents[0].Id;
    private static readonly Guid _smithJonesWeddingId = _seedEvents[1].Id;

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

    public string ModuleName => "Events";

    public Task MigrateAsync(CancellationToken cancellationToken) =>
        db.Database.MigrateAsync(cancellationToken);

    /// <summary>Inserts any seed events and attendees that are missing; existing rows are left untouched.</summary>
    public async Task SeedDevelopmentDataAsync(CancellationToken cancellationToken)
    {
        // Events first: attendees reference them.
        await SeedEventsAsync(cancellationToken);
        await SeedAttendeesAsync(cancellationToken);
    }

    private async Task SeedEventsAsync(CancellationToken cancellationToken)
    {
        var seedIds = _seedEvents.Select(e => e.Id).ToArray();

        var existingIds = await db.Events
            .Where(e => seedIds.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        var missing = _seedEvents
            .Where(e => !existingIds.Contains(e.Id))
            .Select(e => Event.Create(e.Id, e.Name))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        db.Events.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAttendeesAsync(CancellationToken cancellationToken)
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
