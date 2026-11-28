using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Persistence;

namespace SeatingPlanner.Modules.Events.Features.GetEventAttendees;

/// <summary>
/// GET /api/events/{eventId}/attendees — one page of an event's attendees, sortable by date added or full name.
/// Invalid or missing paging/sorting values are clamped to defaults rather than rejected.
/// </summary>
internal static class GetEventAttendees
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    public const string SortByCreatedOn = "createdOn";
    public const string SortByFullName = "fullName";
    public const string SortAscending = "asc";
    public const string SortDescending = "desc";

    /// <summary>Raw query values; page and pageSize are strings so that non-numeric input is clamped too.</summary>
    public sealed record AttendeesQuery(string? Page, string? PageSize, string? SortBy, string? SortDirection);

    public sealed record AttendeeResponse(Guid Id, string FullName, DateTimeOffset CreatedOn);

    /// <summary>A page of attendees. Page, PageSize, SortBy and SortDirection are the effective (clamped) values.</summary>
    public sealed record AttendeesPageResponse(
        AttendeeResponse[] Items,
        int Page,
        int PageSize,
        int TotalCount,
        string SortBy,
        string SortDirection);

    public static RouteHandlerBuilder MapGetEventAttendees(this IEndpointRouteBuilder group) =>
        group.MapGet("/{eventId:guid}/attendees", HandleAsync)
            .WithName("GetEventAttendees")
            .WithSummary("Lists one page of an event's attendees. Query: page, pageSize (max 100), " +
                "sortBy (createdOn|fullName), sortDirection (asc|desc). Invalid values fall back to defaults.");

    internal static async Task<Results<Ok<AttendeesPageResponse>, ProblemHttpResult>> HandleAsync(
        Guid eventId,
        [AsParameters] AttendeesQuery query,
        EventsDbContext db,
        CancellationToken cancellationToken)
    {
        var page = ParsePositiveInt(query.Page) ?? 1;
        var pageSize = Math.Min(ParsePositiveInt(query.PageSize) ?? DefaultPageSize, MaxPageSize);
        var sortByFullName = string.Equals(query.SortBy, SortByFullName, StringComparison.OrdinalIgnoreCase);
        var descending = string.Equals(query.SortDirection, SortDescending, StringComparison.OrdinalIgnoreCase);

        var eventExists = await db.Events.AnyAsync(e => e.Id == eventId, cancellationToken);
        if (!eventExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Event not found",
                detail: $"No event with id '{eventId}' exists.");
        }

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
