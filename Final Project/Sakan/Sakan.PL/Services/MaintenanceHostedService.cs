using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;

namespace Sakan.PL.Services
{
    public sealed class MaintenanceHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IOptions<PlatformOptions> _options;
        private readonly ILogger<MaintenanceHostedService> _logger;

        public MaintenanceHostedService(
            IServiceScopeFactory scopeFactory,
            IOptions<PlatformOptions> options,
            ILogger<MaintenanceHostedService> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalSeconds = Math.Max(1, _options.Value.MaintenanceIntervalSeconds);
            _logger.LogInformation(
                "Maintenance runner started. Interval: {IntervalSeconds} seconds",
                intervalSeconds);

            while (!stoppingToken.IsCancellationRequested)
            {
                await RunTasksAsync();

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private Task RunTasksAsync()
        {
            using (var discoveryScope = _scopeFactory.CreateScope())
            {
                var taskTypes = discoveryScope.ServiceProvider
                    .GetServices<IMaintenanceTask>()
                    .Select(task => task.GetType())
                    .Distinct()
                    .ToList();

                foreach (var taskType in taskTypes)
                {
                    using var taskScope = _scopeFactory.CreateScope();

                    try
                    {
                        var task = (IMaintenanceTask)taskScope.ServiceProvider.GetRequiredService(taskType);
                        var result = task.Run();
                        var level = result.Success ? LogLevel.Information : LogLevel.Warning;
                        _logger.Log(level, "Maintenance task {TaskName}: {Message}", task.Name, result.Message);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Maintenance task {TaskName} failed", taskType.Name);
                    }
                }
            }

            return Task.CompletedTask;
        }
    }
}
