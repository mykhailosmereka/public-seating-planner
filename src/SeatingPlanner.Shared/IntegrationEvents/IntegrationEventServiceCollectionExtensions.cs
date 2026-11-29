using Microsoft.Extensions.DependencyInjection;

namespace SeatingPlanner.Shared.IntegrationEvents;

public static class IntegrationEventServiceCollectionExtensions
{
    /// <summary>OpenTelemetry source of the dispatcher's activities; add it to the tracer provider.</summary>
    public const string ActivitySourceName = IntegrationEventDispatcher.ActivitySourceName;

    /// <summary>
    /// Registers the in-process transport: <see cref="IEventPublisher"/> and the background dispatcher (ADR-0003).
    /// Call it only in the host that delivers events (the Server), never in the MigrationService.
    /// </summary>
    public static IServiceCollection AddIntegrationEvents(this IServiceCollection services)
    {
        services.AddSingleton<IntegrationEventChannel>();
        services.AddSingleton<IEventPublisher, ChannelEventPublisher>();
        services.AddHostedService<IntegrationEventDispatcher>();

        return services;
    }

    /// <summary>Subscribes <typeparamref name="THandler"/> to <typeparamref name="TEvent"/>; call it in <c>Add{Name}Module</c>.</summary>
    public static IServiceCollection AddIntegrationEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IIntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        services.AddScoped<THandler>();
        services.AddSingleton(IntegrationEventSubscription.Create<TEvent, THandler>());

        return services;
    }
}
