using AlarmManagementAPI.Services.Automail;

public class AutomailBackgroundService : BackgroundService
{
    private readonly ILogger<AutomailBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeSpan _interval;

    public AutomailBackgroundService(
        ILogger<AutomailBackgroundService> logger,
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;

        var seconds = configuration.GetValue<int>("TimeSettings:TimerIntervalInSeconds");
        _interval = TimeSpan.FromSeconds(seconds > 0 ? seconds : 60);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Automail Background Service started. Interval: {Interval}", _interval);

        using var timer = new PeriodicTimer(_interval);

        try
        {
            // Run once immediately, then on every tick
            do
            {
                await RunAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }

        _logger.LogInformation("Automail Background Service stopped.");
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<AutomailSchedular>();

            await scheduler.SendAutomail();
        }
        catch (Exception ex)
        {
            // Don't let one failure kill the service
            _logger.LogError(ex, "Automail run failed.");
        }
    }
}