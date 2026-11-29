using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SeatingPlanner.Modules.Attendees.Domain;
using SeatingPlanner.Modules.Attendees.Features.GetAttendees;
using SeatingPlanner.Modules.Attendees.Tests.Infrastructure;
using static SeatingPlanner.Modules.Attendees.Features.GetAttendees.GetAttendees;

namespace SeatingPlanner.Modules.Attendees.Tests.Features;

[Collection(PostgresCollection.Name)]
public sealed class GetAttendeesTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset _baseTime = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task HandleAsync_WithMissingInvalidOrEmptyEventId_ReturnsValidationProblem(string? eventId)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(
            new AttendeesQuery(eventId, null, null, null, null), db, CancellationToken);

        // Assert
        var problem = result.Result.ShouldBeOfType<ValidationProblem>();
        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Errors.ShouldContainKey("eventId");
    }

    [Theory]
    [InlineData("D")]
    [InlineData("N")]
    [InlineData("B")]
    public async Task HandleAsync_WithEventIdInAnyStandardGuidFormatOrCase_ReturnsThatEventsAttendees(string format)
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();
        var rawEventId = eventId.ToString(format).ToUpperInvariant();

        // Act
        var result = await GetAttendees.HandleAsync(
            new AttendeesQuery(rawEventId, null, null, null, null), db, CancellationToken);

        // Assert
        OkValue(result).TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task HandleAsync_WithEventWithoutAttendees_ReturnsOkWithEmptyPage()
    {
        // Arrange: events are owned by the Events context, so an event this module has no
        // attendees for (whether or not it exists) is just an empty list.
        var database = await postgres.CreateDatabaseAsync();
        await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(Guid.CreateVersion7()), db, CancellationToken);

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
        var galaId = Guid.CreateVersion7();
        var dinnerId = Guid.CreateVersion7();
        var galaAttendee = Attendee.Create(galaId, "Ada Lovelace", _baseTime);
        await database.SeedAsync(
            galaAttendee,
            Attendee.Create(dinnerId, "Alan Turing", _baseTime),
            Attendee.Create(dinnerId, "Grace Hopper", _baseTime.AddMinutes(1)));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(galaId), db, CancellationToken);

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
        var eventId = await SeedAttendeesInCreationOrderAsync(database, "Charlie", "Alice", "Bob");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(eventId), db, CancellationToken);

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
        var eventId = await SeedAttendeesInCreationOrderAsync(database, "Charlie", "Alice", "Bob");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(
            Query(eventId, sortBy: "createdOn", sortDirection: "desc"), db, CancellationToken);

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
        var eventId = await SeedAttendeesInCreationOrderAsync(database, "Bob", "Charlie", "Alice");
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(
            Query(eventId, sortBy: sortBy, sortDirection: sortDirection), db, CancellationToken);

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
        var eventId = Guid.CreateVersion7();
        var lowId = Guid.Parse("01a1ca7b-0000-7000-8000-000000000001");
        var highId = Guid.Parse("01a1ca7b-0000-7000-8000-000000000002");
        await database.SeedAsync(
            Attendee.Create(highId, eventId, "Same Name", _baseTime),
            Attendee.Create(lowId, eventId, "Same Name", _baseTime));
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(eventId, sortBy: sortBy), db, CancellationToken);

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
        var (eventId, attendees) = await SeedAttendeesAsync(database, 60);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(eventId, page: pageNumber), db, CancellationToken);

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
        var (eventId, _) = await SeedAttendeesAsync(database, 60);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(Query(eventId, page: "4"), db, CancellationToken);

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
        var (eventId, _) = await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();
        var maxInt = int.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = await GetAttendees.HandleAsync(
            Query(eventId, page: maxInt, pageSize: maxInt), db, CancellationToken);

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
        var (eventId, _) = await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        var result = await GetAttendees.HandleAsync(
            new AttendeesQuery(eventId.ToString(), page, pageSize, sortBy, sortDirection), db, CancellationToken);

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
        var (eventId, _) = await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();

        // Act
        await GetAttendees.HandleAsync(Query(eventId), db, CancellationToken);

        // Assert
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithCancelledToken_Throws()
    {
        // Arrange
        var database = await postgres.CreateDatabaseAsync();
        var (eventId, _) = await SeedAttendeesAsync(database, 3);
        await using var db = database.CreateDbContext();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => GetAttendees.HandleAsync(Query(eventId), db, cts.Token));

        // Assert
        exception.ShouldBeAssignableTo<OperationCanceledException>();
    }

    private static AttendeesQuery Query(
        Guid eventId, string? page = null, string? pageSize = null, string? sortBy = null, string? sortDirection = null) =>
        new(eventId.ToString(), page, pageSize, sortBy, sortDirection);

    private static AttendeesPageResponse OkValue(Results<Ok<AttendeesPageResponse>, ValidationProblem> result)
    {
        var ok = result.Result.ShouldBeOfType<Ok<AttendeesPageResponse>>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        return ok.Value.ShouldNotBeNull();
    }

    /// <summary>Seeds attendees of a new event id, added one minute apart in the given order; returns the event id.</summary>
    private static async Task<Guid> SeedAttendeesInCreationOrderAsync(TestDatabase database, params string[] names)
    {
        var eventId = Guid.CreateVersion7();
        await database.SeedAsync(names
            .Select((name, i) => Attendee.Create(eventId, name, _baseTime.AddMinutes(i)))
            .ToArray());
        return eventId;
    }

    /// <summary>Seeds <paramref name="count"/> attendees of a new event id, returned in CreatedOn order.</summary>
    private static async Task<(Guid EventId, Attendee[] Attendees)> SeedAttendeesAsync(TestDatabase database, int count)
    {
        var eventId = Guid.CreateVersion7();
        var attendees = Enumerable.Range(0, count)
            .Select(i => Attendee.Create(eventId, $"Attendee {i:D2}", _baseTime.AddMinutes(i)))
            .ToArray();
        await database.SeedAsync(attendees);
        return (eventId, attendees);
    }
}
