using SeatingPlanner.Modules.Attendees.Domain;

namespace SeatingPlanner.Modules.Attendees.Tests.Domain;

public sealed class AttendeeTests
{
    private static readonly Guid _eventId = Guid.Parse("01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255");
    private static readonly DateTimeOffset _createdOn = new(2026, 10, 1, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidInput_ReturnsAttendeeWithAllFieldsAndVersion7Id()
    {
        // Arrange
        const string fullName = "Zoë Ångström";

        // Act
        var attendee = Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        attendee.Id.Version.ShouldBe(7);
        attendee.EventId.ShouldBe(_eventId);
        attendee.FullName.ShouldBe(fullName);
        attendee.CreatedOn.ShouldBe(_createdOn);
    }

    [Fact]
    public void Create_CalledTwice_ReturnsDistinctIds()
    {
        // Arrange
        const string fullName = "Ada Lovelace";

        // Act
        var first = Attendee.Create(_eventId, fullName, _createdOn);
        var second = Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void Create_WithExplicitId_UsesThatId()
    {
        // Arrange
        var id = Guid.Parse("01a1ca7b-0000-7000-8000-000000000001");

        // Act
        var attendee = Attendee.Create(id, _eventId, "Ada Lovelace", _createdOn);

        // Assert
        attendee.Id.ShouldBe(id);
    }

    [Fact]
    public void Create_WithFullNameAtMaxLength_Succeeds()
    {
        // Arrange
        var fullName = new string('a', Attendee.FullNameMaxLength);

        // Act
        var attendee = Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        attendee.FullName.Length.ShouldBe(Attendee.FullNameMaxLength);
    }

    [Fact]
    public void Create_WithFullNameOverMaxLength_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var fullName = new string('a', Attendee.FullNameMaxLength + 1);

        // Act
        var act = () => Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        act.ShouldThrow<ArgumentOutOfRangeException>().ParamName.ShouldBe("fullName");
    }

    [Fact]
    public void Create_WithNullFullName_ThrowsArgumentNullException()
    {
        // Arrange
        string fullName = null!;

        // Act
        var act = () => Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        act.ShouldThrow<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Create_WithEmptyOrWhitespaceFullName_ThrowsArgumentException(string fullName)
    {
        // Arrange (fullName supplied by InlineData)

        // Act
        var act = () => Attendee.Create(_eventId, fullName, _createdOn);

        // Assert
        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("fullName");
    }

    [Fact]
    public void Create_WithEmptyEventId_ThrowsArgumentException()
    {
        // Arrange
        var eventId = Guid.Empty;

        // Act
        var act = () => Attendee.Create(eventId, "Ada Lovelace", _createdOn);

        // Assert
        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("eventId");
    }

    [Fact]
    public void Create_WithNonUtcCreatedOn_ThrowsArgumentException()
    {
        // Arrange
        var createdOn = new DateTimeOffset(2026, 10, 1, 9, 30, 0, TimeSpan.FromHours(2));

        // Act
        var act = () => Attendee.Create(_eventId, "Ada Lovelace", createdOn);

        // Assert
        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("createdOn");
    }
}
