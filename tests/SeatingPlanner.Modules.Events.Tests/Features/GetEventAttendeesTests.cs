using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SeatingPlanner.Modules.Events.Domain;
using SeatingPlanner.Modules.Events.Features.GetEventAttendees;
using SeatingPlanner.Modules.Events.Tests.Infrastructure;
using static SeatingPlanner.Modules.Events.Features.GetEventAttendees.GetEventAttendees;

namespace SeatingPlanner.Modules.Events.Tests.Features;

[Collection(PostgresCollection.Name)]
public sealed class GetEventAttendeesTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset _baseTime = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_WithUnknownEvent_ReturnsNotFoundProblem()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await database.SeedAsync(Event.Create("Charity Gala"));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(Guid.CreateVersion7(), Query(), db, CancellationToken);

        // Assert
        var problem = result.Result.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        problem.ProblemDetails.Title.ShouldBe("Event not found");
    }

    [Fact]
    public async Task HandleAsync_WithEventWithoutAttendees_ReturnsOkWithEmptyPage()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(@event.Id, Query(), db, CancellationToken);

        // Assert
        var ok = result.Result.ShouldBeOfType<Ok<AttendeesPageResponse>>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldNotBeNull();
        ok.Value.Items.ShouldBeEmpty();
        ok.Value.TotalCount.ShouldBe(0);
        ok.Value.Page.ShouldBe(1);
    }

    [Fact]
    public async Task HandleAsync_WithAttendeesOfOtherEvents_ReturnsOnlyRequestedEventsAttendees()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var gala = Event.Create("Charity Gala");
        var dinner = Event.Create("Annual Company Dinner");
        await database.SeedAsync(gala, dinner);
        var galaAttendee = Attendee.Create(gala.Id, "Ada Lovelace", _baseTime);
        await database.SeedAsync(
            galaAttendee,
            Attendee.Create(dinner.Id, "Alan Turing", _baseTime),
            Attendee.Create(dinner.Id, "Grace Hopper", _baseTime.AddMinutes(1)));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(gala.Id, Query(), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.TotalCount.ShouldBe(1);
        page.Items.ShouldHaveSingleItem()
            .ShouldBe(new AttendeeResponse(galaAttendee.Id, "Ada Lovelace", _baseTime));
    }

    [Fact]
    public async Task HandleAsync_WithoutSort_ReturnsAttendeesByCreatedOnAscending()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var eventId = await SeedEventWithNamesInCreationOrderAsync(database, "Charlie", "Alice", "Bob");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(eventId, Query(), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.Items.Select(a => a.FullName).ShouldBe(["Charlie", "Alice", "Bob"]);
        page.SortBy.ShouldBe(SortByCreatedOn);
        page.SortDirection.ShouldBe(SortAscending);
    }

    [Fact]
    public async Task HandleAsync_WithCreatedOnDescending_ReturnsNewestFirst()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var eventId = await SeedEventWithNamesInCreationOrderAsync(database, "Charlie", "Alice", "Bob");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(
            eventId, Query(sortBy: "createdOn", sortDirection: "desc"), db, CancellationToken);

        // Assert
        OkValue(result).Items.Select(a => a.FullName).ShouldBe(["Bob", "Alice", "Charlie"]);
    }

    // Same-case ASCII names keep the expected order independent of the server's collation.
    [Theory]
    [InlineData("fullName", "asc", new[] { "Alice", "Bob", "Charlie" }, "asc")]
    [InlineData("FULLNAME", "ASC", new[] { "Alice", "Bob", "Charlie" }, "asc")]
    [InlineData("fullName", "desc", new[] { "Charlie", "Bob", "Alice" }, "desc")]
    [InlineData("FullName", "Desc", new[] { "Charlie", "Bob", "Alice" }, "desc")]
    public async Task HandleAsync_WithFullNameSort_ReturnsAttendeesByNameAndEchoesSort(
        string sortBy, string sortDirection, string[] expectedNames, string expectedDirection)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var eventId = await SeedEventWithNamesInCreationOrderAsync(database, "Bob", "Charlie", "Alice");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(
            eventId, Query(sortBy: sortBy, sortDirection: sortDirection), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.Items.Select(a => a.FullName).ShouldBe(expectedNames);
        page.SortBy.ShouldBe(SortByFullName);
        page.SortDirection.ShouldBe(expectedDirection);
    }

    [Theory]
    [InlineData("createdOn")]
    [InlineData("fullName")]
    public async Task HandleAsync_WithEqualSortValues_BreaksTiesById(string sortBy)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event);
        var lowId = Guid.Parse("01a1ca7b-0000-7000-8000-000000000001");
        var highId = Guid.Parse("01a1ca7b-0000-7000-8000-000000000002");
        await database.SeedAsync(
            Attendee.Create(highId, @event.Id, "Same Name", _baseTime),
            Attendee.Create(lowId, @event.Id, "Same Name", _baseTime));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(@event.Id, Query(sortBy: sortBy), db, CancellationToken);

        // Assert
        OkValue(result).Items.Select(a => a.Id).ShouldBe([lowId, highId]);
    }

    [Theory]
    [InlineData("1", 0, 25)]
    [InlineData("2", 25, 25)]
    [InlineData("3", 50, 10)]
    public async Task HandleAsync_WithSixtyAttendees_ReturnsRequestedPage(string pageNumber, int expectedSkip, int expectedCount)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, attendees) = await SeedEventWithAttendeesAsync(database, 60);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(eventId, Query(page: pageNumber), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.TotalCount.ShouldBe(60);
        page.Page.ShouldBe(int.Parse(pageNumber, System.Globalization.CultureInfo.InvariantCulture));
        page.PageSize.ShouldBe(DefaultPageSize);
        page.Items.Select(a => a.Id).ShouldBe(attendees.Skip(expectedSkip).Take(expectedCount).Select(a => a.Id));
    }

    [Fact]
    public async Task HandleAsync_WithPagePastTheEnd_ReturnsEmptyItemsWithRealTotal()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedEventWithAttendeesAsync(database, 60);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(eventId, Query(page: "4"), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(60);
        page.Page.ShouldBe(4);
    }

    [Fact]
    public async Task HandleAsync_WithMaxIntPageAndMaxPageSize_ReturnsEmptyItemsWithoutOverflow()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedEventWithAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();
        var maxInt = int.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = await GetEventAttendees.HandleAsync(
            eventId, Query(page: maxInt, pageSize: maxInt), db, CancellationToken);

        // Assert
        var page = OkValue(result);
        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(3);
        page.Page.ShouldBe(int.MaxValue);
        page.PageSize.ShouldBe(MaxPageSize);
    }

    [Theory]
    [InlineData(null, null, null, null, 1, 25, "createdOn", "asc")]
    [InlineData("0", "0", "", "", 1, 25, "createdOn", "asc")]
    [InlineData("-1", "-5", "bogus", "sideways", 1, 25, "createdOn", "asc")]
    [InlineData("abc", "1.5", " fullName", "desc ", 1, 25, "createdOn", "asc")]
    [InlineData("2", "101", "fullName", "desc", 2, 100, "fullName", "desc")]
    [InlineData("1", "2147483647", "createdOn", "asc", 1, 100, "createdOn", "asc")]
    [InlineData("1", "100", null, "desc", 1, 100, "createdOn", "desc")]
    [InlineData("1", "1", "fullName", null, 1, 1, "fullName", "asc")]
    public async Task HandleAsync_WithInvalidOrBoundaryQueryValues_ClampsAndEchoesEffectiveValues(
        string? page,
        string? pageSize,
        string? sortBy,
        string? sortDirection,
        int expectedPage,
        int expectedPageSize,
        string expectedSortBy,
        string expectedSortDirection)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedEventWithAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetEventAttendees.HandleAsync(
            eventId, new AttendeesQuery(page, pageSize, sortBy, sortDirection), db, CancellationToken);

        // Assert
        var response = OkValue(result);
        response.Page.ShouldBe(expectedPage);
        response.PageSize.ShouldBe(expectedPageSize);
        response.SortBy.ShouldBe(expectedSortBy);
        response.SortDirection.ShouldBe(expectedSortDirection);
        response.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task HandleAsync_Always_DoesNotTrackEntities()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedEventWithAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        await GetEventAttendees.HandleAsync(eventId, Query(), db, CancellationToken);

        // Assert
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithCancelledToken_Throws()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedEventWithAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => GetEventAttendees.HandleAsync(eventId, Query(), db, cts.Token));

        // Assert
        exception.ShouldBeAssignableTo<OperationCanceledException>();
    }

    private static AttendeesQuery Query(
        string? page = null, string? pageSize = null, string? sortBy = null, string? sortDirection = null) =>
        new(page, pageSize, sortBy, sortDirection);

    private static AttendeesPageResponse OkValue(Results<Ok<AttendeesPageResponse>, ProblemHttpResult> result)
    {
        var ok = result.Result.ShouldBeOfType<Ok<AttendeesPageResponse>>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        return ok.Value.ShouldNotBeNull();
    }

    /// <summary>Seeds an event whose attendees were added one minute apart, in the given order.</summary>
    private static async Task<Guid> SeedEventWithNamesInCreationOrderAsync(TestDatabase database, params string[] names)
    {
        var @event = Event.Create("Charity Gala");
        await database.SeedAsync(@event);
        await database.SeedAsync(names
            .Select((name, i) => Attendee.Create(@event.Id, name, _baseTime.AddMinutes(i)))
            .ToArray());
        return @event.Id;
    }

    /// <summary>Seeds an event with <paramref name="count"/> attendees, returned in CreatedOn order.</summary>
    private static async Task<(Guid EventId, Attendee[] Attendees)> SeedEventWithAttendeesAsync(TestDatabase database, int count)
    {
        var @event = Event.Create("Annual Company Dinner");
        await database.SeedAsync(@event);
        var attendees = Enumerable.Range(0, count)
            .Select(i => Attendee.Create(@event.Id, $"Attendee {i:D2}", _baseTime.AddMinutes(i)))
            .ToArray();
        await database.SeedAsync(attendees);
        return (@event.Id, attendees);
    }
}
