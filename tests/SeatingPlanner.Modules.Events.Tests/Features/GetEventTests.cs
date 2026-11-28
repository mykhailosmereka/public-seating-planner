using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Features.GetEvent;
using SeatingPlanner.Modules.Events.Tests.Infrastructure;
using static SeatingPlanner.Modules.Events.Features.GetEvent.GetEvent;

namespace SeatingPlanner.Modules.Events.Tests.Features;

[Collection(PostgresCollection.Name)]
public sealed class GetEventTests(PostgresFixture postgres)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_WithExistingEvent_ReturnsOkWithIdAndName()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event, Event.Create("Graduation Ceremony"));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEvent.HandleAsync(@event.Id, db, CancellationToken);

        // Assert
        var ok = result.Result.ShouldBeOfType<Ok<EventResponse>>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(new EventResponse(@event.Id, "Charity Gala"));
    }

    [Fact]
    public async Task HandleAsync_WithUnknownEvent_ReturnsNotFoundProblem()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await database.SeedAsync(Event.Create("Charity Gala"));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEvent.HandleAsync(Guid.CreateVersion7(), db, CancellationToken);

        // Assert
        var problem = result.Result.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        problem.ProblemDetails.Title.ShouldBe("Event not found");
    }

    [Fact]
    public async Task HandleAsync_Always_DoesNotTrackEntities()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event);
        await using var db = database.CreateDbContext();

        // Act
        await GetEvent.HandleAsync(@event.Id, db, CancellationToken);

        // Assert
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithCancelledToken_Throws()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await using var db = database.CreateDbContext();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => GetEvent.HandleAsync(Guid.CreateVersion7(), db, cts.Token));

        // Assert
        exception.ShouldBeAssignableTo<OperationCanceledException>();
    }
}
