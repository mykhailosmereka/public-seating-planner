using Microsoft.Extensions.Logging;
using SeatingPlanner.Shared.IntegrationEvents;

namespace SeatingPlanner.Shared.Tests.IntegrationEvents;

public sealed class IntegrationEventDispatcherTests
{
    [Fact]
    public async Task PublishAsync_WithTwoSubscribedHandlers_DeliversTheEventToBoth()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services
                .AddIntegrationEventHandler<SampleEvent, FirstSampleHandler>()
                .AddIntegrationEventHandler<SampleEvent, SecondSampleHandler>(),
            ct);
        var published = new SampleEvent("hello");

        // Act
        await host.Publisher.PublishAsync(published, ct);

        // Assert
        await host.Handled.WaitForAsync(2, ct);
        host.Handled.All.Select(h => h.Handler).ShouldBe([nameof(FirstSampleHandler), nameof(SecondSampleHandler)], ignoreOrder: true);
        host.Handled.All.ShouldAllBe(h => ReferenceEquals(h.Event, published));
    }

    [Fact]
    public async Task PublishAsync_WithTwoHandlers_RunsEachHandlerInItsOwnScope()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services
                .AddIntegrationEventHandler<SampleEvent, FirstSampleHandler>()
                .AddIntegrationEventHandler<SampleEvent, SecondSampleHandler>(),
            ct);

        // Act
        await host.Publisher.PublishAsync(new SampleEvent("scopes"), ct);

        // Assert
        await host.Handled.WaitForAsync(2, ct);
        host.Handled.All.Select(h => h.Scope).Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public async Task PublishAsync_WhenOneHandlerFails_StillRunsTheOthersAndLogsTheFailure()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services
                .AddIntegrationEventHandler<SampleEvent, FailingSampleHandler>()
                .AddIntegrationEventHandler<SampleEvent, FirstSampleHandler>(),
            ct);
        var published = new SampleEvent("boom");

        // Act
        await host.Publisher.PublishAsync(published, ct);

        // Assert
        await host.Handled.WaitForAsync(1, ct);
        host.Handled.All.Single().Handler.ShouldBe(nameof(FirstSampleHandler));
        var error = host.Logs.Entries.ShouldHaveSingleItem();
        error.Level.ShouldBe(LogLevel.Error);
        error.Exception.ShouldBeOfType<InvalidOperationException>();
        error.Message.ShouldContain(nameof(FailingSampleHandler));
        error.Message.ShouldContain(published.EventId.ToString());
    }

    [Fact]
    public async Task PublishAsync_AfterAHandlerFailed_KeepsDispatchingLaterEvents()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services
                .AddIntegrationEventHandler<SampleEvent, FailingSampleHandler>()
                .AddIntegrationEventHandler<SampleEvent, FirstSampleHandler>(),
            ct);
        await host.Publisher.PublishAsync(new SampleEvent("first"), ct);
        await host.Handled.WaitForAsync(1, ct);

        // Act
        await host.Publisher.PublishAsync(new SampleEvent("second"), ct);

        // Assert
        await host.Handled.WaitForAsync(2, ct);
        host.Dispatcher.ExecuteTask.ShouldNotBeNull().IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task PublishAsync_WithNoSubscribedHandler_DropsTheEventWithoutError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services.AddIntegrationEventHandler<SampleEvent, FirstSampleHandler>(),
            ct);

        // Act
        await host.Publisher.PublishAsync(new OtherEvent(), ct);

        // Assert
        await host.Publisher.PublishAsync(new SampleEvent("after"), ct);
        await host.Handled.WaitForAsync(1, ct);
        host.Handled.All.Single().Event.ShouldBeOfType<SampleEvent>();
        host.Logs.Entries.ShouldNotContain(entry => entry.Level >= LogLevel.Warning);
        host.Dispatcher.ExecuteTask.ShouldNotBeNull().IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task StopAsync_WhileIdle_CompletesTheDispatcher()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(_ => { }, ct);

        // Act
        await host.StopAsync(ct);

        // Assert
        // .NET 10 starts ExecuteAsync via Task.Run(..., stoppingToken): stopping before it is scheduled
        // leaves the task Canceled, which the host treats as a clean stop. Only a fault is a failure.
        var execution = host.Dispatcher.ExecuteTask.ShouldNotBeNull();
        execution.IsCompleted.ShouldBeTrue();
        execution.IsFaulted.ShouldBeFalse();
    }

    [Fact]
    public async Task StopAsync_WhileAHandlerRuns_CancelsItAndCompletesTheDispatcher()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var host = await DispatcherHost.StartAsync(
            services => services.AddIntegrationEventHandler<SampleEvent, BlockingSampleHandler>(),
            ct);
        await host.Publisher.PublishAsync(new SampleEvent("block"), ct);
        await host.Handled.WaitForAsync(1, ct);

        // Act
        await host.StopAsync(ct);

        // Assert
        var execution = host.Dispatcher.ExecuteTask.ShouldNotBeNull();
        execution.IsCompletedSuccessfully.ShouldBeTrue();
        host.Logs.Entries.ShouldNotContain(entry => entry.Level >= LogLevel.Warning);
    }
}
