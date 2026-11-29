using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Modules.Attendees.Persistence;

namespace SeatingPlanner.Modules.Attendees.Features.GetAttendees;

/// <summary>
/// GET /api/attendees?eventId={eventId} — one page of an event's attendees, sortable by date added or full name.
/// The event id is required. Invalid or missing paging/sorting values are clamped to defaults rather than rejected.
/// </summary>
/// <remarks>
/// Events are owned by the Events context, so this slice does not check that the event exists:
/// an unknown event simply has no attendees.
/// </remarks>
internal static class GetAttendees
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    public const string SortByCreatedOn = "createdOn";
    public const string SortByFullName = "fullName";
    public const string SortAscending = "asc";
    public const string SortDescending = "desc";

    /// <summary>
    /// Raw query values. All are strings so that the handler validates the event id and clamps
    /// non-numeric paging input itself, instead of the framework rejecting it.
    /// </summary>
    public sealed record AttendeesQuery(string? EventId, string? Page, string? PageSize, string? SortBy, string? SortDirection);

    public sealed record AttendeeResponse(Guid Id, string FullName, DateTimeOffset CreatedOn);

    /// <summary>A page of attendees. Page, PageSize, SortBy and SortDirection are the effective (clamped) values.</summary>
    public sealed record AttendeesPageResponse(
        AttendeeResponse[] Items,
        int Page,
        int PageSize,
        int TotalCount,
        string SortBy,
        string SortDirection);

    public static RouteHandlerBuilder MapGetAttendees(this IEndpointRouteBuilder group) =>
        group.MapGet("/", HandleAsync)
            .WithName("GetAttendees")
            .WithSummary("Lists one page of an event's attendees. Query: eventId (required), page, pageSize (max 100), " +
                "sortBy (createdOn|fullName), sortDirection (asc|desc). Invalid paging or sorting values fall back to defaults.");

    internal static async Task<Results<Ok<AttendeesPageResponse>, ValidationProblem>> HandleAsync(
        [AsParameters] AttendeesQuery query,
        AttendeesDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(query.EventId, CultureInfo.InvariantCulture, out var eventId) || eventId == Guid.Empty)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["eventId"] = ["A valid, non-empty event id is required."],
            });
        }

        var page = ParsePositiveInt(query.Page) ?? 1;
        var pageSize = Math.Min(ParsePositiveInt(query.PageSize) ?? DefaultPageSize, MaxPageSize);
        var sortByFullName = string.Equals(query.SortBy, SortByFullName, StringComparison.OrdinalIgnoreCase);
        var descending = string.Equals(query.SortDirection, SortDescending, StringComparison.OrdinalIgnoreCase);

        var attendees = db.Attendees.AsNoTracking().Where(a => a.EventId == eventId);

        var totalCount = await attendees.CountAsync(cancellationToken);

        // A huge page number cannot overflow: anything past int.MaxValue rows is simply an empty page.
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= totalCount
            ? []
            : await Sort(attendees, sortByFullName, descending)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(a => new AttendeeResponse(a.Id, a.FullName, a.CreatedOn))
                .ToArrayAsync(cancellationToken);

        return TypedResults.Ok(new AttendeesPageResponse(
            items,
            page,
            pageSize,
            totalCount,
            sortByFullName ? SortByFullName : SortByCreatedOn,
            descending ? SortDescending : SortAscending));
    }

    // Id is the tie-breaker so paging is stable when names or timestamps are equal.
    private static IQueryable<Attendee> Sort(IQueryable<Attendee> attendees, bool byFullName, bool descending)
    {
        if (byFullName)
        {
            return descending
                ? attendees.OrderByDescending(a => a.FullName).ThenByDescending(a => a.Id)
                : attendees.OrderBy(a => a.FullName).ThenBy(a => a.Id);
        }

        return descending
            ? attendees.OrderByDescending(a => a.CreatedOn).ThenByDescending(a => a.Id)
            : attendees.OrderBy(a => a.CreatedOn).ThenBy(a => a.Id);
    }

    private static int? ParsePositiveInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : null;
}
