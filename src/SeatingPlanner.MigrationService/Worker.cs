using System.Diagnostics;
using SeatingPlanner.Shared.Persistence;

namespace SeatingPlanner.MigrationService;

/// <summary>
/// Applies EF Core migrations for every module, seeds sample data in Development, then exits.
/// The AppHost starts the Server only after this completes successfully.
/// </summary>
internal sealed partial class Worker(
    IServiceProvider serviceProvider,
    IHostEnvironment environment,
    IHostApplicationLifetime lifetime,
    ILogger<Worker> logger) : BackgroundService
{
    public const string ActivitySourceName = "SeatingPlanner.MigrationService";

    private static readonly ActivitySource _activitySource = new(ActivitySourceName);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var activity = _activitySource.StartActivity("Migrating databases", ActivityKind.Client);

        try
        {
            await using var scope = serviceProvider.CreateAsyncScope();
            var initializers = scope.ServiceProvider.GetServices<IModuleDatabaseInitializer>();

            foreach (var initializer in initializers)
            {
                LogApplyingMigrations(logger, initializer.ModuleName);
                await initializer.MigrateAsync(stoppingToken);

                if (environment.IsDevelopment())
                {
                    LogSeedingDevelopmentData(logger, initializer.ModuleName);
                    await initializer.SeedDevelopmentDataAsync(stoppingToken);
                }
            }
        }
        catch (Exception ex)
        {
            activity?.AddException(ex);
            LogMigrationFailed(logger, ex);

            // A non-zero exit code makes Aspire's WaitForCompletion keep the Server from starting.
            Environment.ExitCode = 1;
        }

        lifetime.StopApplication();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying migrations for module {Module}")]
    private static partial void LogApplyingMigrations(ILogger logger, string module);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeding development data for module {Module}")]
    private static partial void LogSeedingDevelopmentData(ILogger logger, string module);

    [LoggerMessage(Level = LogLevel.Error, Message = "Database migration failed")]
    private static partial void LogMigrationFailed(ILogger logger, Exception exception);
}
