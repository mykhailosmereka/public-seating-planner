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
    // alphabetical order. Includes diacritics, apostrophes, lower-case and Ukrainian names. The names are food
    // words plus "Test" ("Тест"), so nobody can mistake them for real people's personal data.
    private static readonly string[] _annualCompanyDinnerAttendees =
    [
        "Orange Test", "Éclair Test", "Apple Test", "Jalapeño Test", "Hazelnut Test",
        "Żurek Test", "Борщ Тест", "Phở Test", "Grape Test", "S'more Test",
        "Вареник Тест", "Jackfruit Test", "satsuma Test", "Avocado Test", "Nectarine Test",
        "Émincé Test", "Leek Test", "Паляниця Тест", "Cherry Test", "Smørrebrød Test",
        "Fennel Test", "Müsli Test", "Endive Test", "Börek Test", "Lemon Test",
        "Maçã Test", "Аґрус Тест", "Almond Test", "Cranberry Test", "М'ята Тест",
        "Hořčice Test", "Elderberry Test", "Kiwi Test", "Dill Test", "Yam Test",
        "Їжа Тест", "Olive Test", "Zucchini Test", "Honeydew Test", "Açaí Test",
        "узвар Тест", "Eggplant Test", "Melon Test", "Parsnip Test", "Za'atar Test",
        "Chickpea Test", "Artichoke Test", "Щавель Тест", "Damson Test", "Plum Test",
        "Shallot Test", "Asparagus Test", "Голубці Тест", "Kadayıf Test", "Jicama Test",
        "Marrow Test", "Juniper Test", "Ірис Тест", "Kohlrabi Test", "Sorrel Test",
    ];

    private static readonly string[] _smithJonesWeddingAttendees =
    [
        "Rhubarb Test", "Daikon Test", "Marjoram Test", "Oregano Test", "Hominy Test",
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
