namespace SeatingPlanner.Shared.Tests.IntegrationEvents;

public sealed class IntegrationEventTests
{
    [Fact]
    public void Constructor_ByDefault_SetsVersion7EventIdAndUtcNow()
    {
        // Arrange
        var before = DateTimeOffset.UtcNow;

        // Act
        var integrationEvent = new SampleEvent("payload");

        // Assert
        integrationEvent.EventId.Version.ShouldBe(7);
        integrationEvent.OccurredOn.Offset.ShouldBe(TimeSpan.Zero);
        integrationEvent.OccurredOn.ShouldBeInRange(before, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Constructor_CalledTwice_ReturnsDistinctEventIds()
    {
        // Arrange
        const string payload = "payload";

        // Act
        var first = new SampleEvent(payload);
        var second = new SampleEvent(payload);

        // Assert
        first.EventId.ShouldNotBe(second.EventId);
    }
}
