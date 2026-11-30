using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SeatingPlanner.Shared.IntegrationEvents;
using SeatingPlanner.Shared.Tests.Infrastructure;

namespace SeatingPlanner.Shared.Tests.IntegrationEvents;

/// <summary>The real transport (<c>AddIntegrationEvents</c>) on a service provider, with the dispatcher started.</summary>
internal sealed class DispatcherHost : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private bool _stopped;

    private DispatcherHost(ServiceProvider services, BackgroundService dispatcher, RecordingLoggerProvider logs)
    {
        _services = services;
        Dispatcher = dispatcher;
        Logs = logs;
    }

    public BackgroundService Dispatcher { get; }

    public RecordingLoggerProvider Logs { get; }

    public HandledEvents Handled => _services.GetRequiredService<HandledEvents>();

    public IEventPublisher Publisher => _services.GetRequiredService<IEventPublisher>();

    public static async Task<DispatcherHost> StartAsync(Action<IServiceCollection> subscribe, CancellationToken cancellationToken)
    {
        var logs = new RecordingLoggerProvider();
        var services = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace))
            .AddSingleton<HandledEvents>()
            .AddScoped<ScopeMarker>()
            .AddIntegrationEvents();
        subscribe(services);

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        var dispatcher = provider.GetServices<IHostedService>().OfType<BackgroundService>().Single();
        await dispatcher.StartAsync(cancellationToken);

        return new DispatcherHost(provider, dispatcher, logs);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stopped = true;
        await Dispatcher.StopAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_stopped)
        {
            await Dispatcher.StopAsync(CancellationToken.None);
        }

        await _services.DisposeAsync();
    }
}
