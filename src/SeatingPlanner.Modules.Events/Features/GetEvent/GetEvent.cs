using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Persistence;

namespace SeatingPlanner.Modules.Events.Features.GetEvent;

/// <summary>GET /api/events/{eventId} — a single event.</summary>
internal static class GetEvent
{
    public sealed record EventResponse(Guid Id, string Name);

    public static RouteHandlerBuilder MapGetEvent(this IEndpointRouteBuilder group) =>
        group.MapGet("/{eventId:guid}", HandleAsync)
            .WithName("GetEvent")
            .WithSummary("Gets a single event by id.");

    internal static async Task<Results<Ok<EventResponse>, ProblemHttpResult>> HandleAsync(
        Guid eventId,
        EventsDbContext db,
        CancellationToken cancellationToken)
    {
        var @event = await db.Events
            .AsNoTracking()
            .Where(e => e.Id == eventId)
            .Select(e => new EventResponse(e.Id, e.Name))
            .SingleOrDefaultAsync(cancellationToken);

        return @event is null
            ? TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Event not found",
                detail: $"No event with id '{eventId}' exists.")
            : TypedResults.Ok(@event);
    }
}
