using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SeatingPlanner.Shared.IntegrationEvents;

/// <summary>
/// Reads published events from the channel and hands each one to every handler subscribed to its exact type.
/// Each handler runs in its own DI scope (its own <c>DbContext</c>). A failing handler is logged and traced,
/// and the others and the dispatcher keep going. An event without a handler is dropped.
/// </summary>
internal sealed partial class IntegrationEventDispatcher(
    IntegrationEventChannel channel,
    IEnumerable<IntegrationEventSubscription> subscriptions,
    IServiceScopeFactory scopeFactory,
    ILogger<IntegrationEventDispatcher> logger) : BackgroundService
{
    public const string ActivitySourceName = "SeatingPlanner.IntegrationEvents";

    private static readonly ActivitySource _activitySource = new(ActivitySourceName);

    private readonly ILookup<Type, IntegrationEventSubscription> _subscriptionsByEvent =
        subscriptions.ToLookup(subscription => subscription.EventType);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var integrationEvent in channel.Reader.ReadAllAsync(stoppingToken))
            {
                await DispatchAsync(integrationEvent, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping.
        }
    }

    private async Task DispatchAsync(IIntegrationEvent integrationEvent, CancellationToken stoppingToken)
    {
        var eventType = integrationEvent.GetType();

        if (!_subscriptionsByEvent.Contains(eventType))
        {
            LogNoHandler(eventType.Name, integrationEvent.EventId);
            return;
        }

        foreach (var subscription in _subscriptionsByEvent[eventType])
        {
            stoppingToken.ThrowIfCancellationRequested();

            using var activity = _activitySource.StartActivity($"{eventType.Name} handle", ActivityKind.Consumer);
            activity?.SetTag("integration_event.type", eventType.FullName);
            activity?.SetTag("integration_event.id", integrationEvent.EventId);
            activity?.SetTag("integration_event.handler", subscription.HandlerType.FullName);

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await subscription.InvokeAsync(scope.ServiceProvider, integrationEvent, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                activity?.AddException(exception);
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                LogHandlerFailed(exception, subscription.HandlerType.Name, eventType.Name, integrationEvent.EventId);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "No handler for integration event {EventType} {EventId}; dropped")]
    private partial void LogNoHandler(string eventType, Guid eventId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Handler {Handler} failed for integration event {EventType} {EventId}")]
    private partial void LogHandlerFailed(Exception exception, string handler, string eventType, Guid eventId);
}
