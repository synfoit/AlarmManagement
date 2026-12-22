using AlarmManagementAPI.Services.ETL;

namespace AlarmManagementAPI.BackGroundService
{
    public class EtlExecutionWork : BackgroundService

    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EtlExecutionWork> _logger;
        public EtlExecutionWork(IServiceScopeFactory scopeFactory, ILogger<EtlExecutionWork> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<EtlExecutionService>();
                    // loop over all configured collectors
                    foreach (var c in await service.GetEtlConfigurationIdsAsync())
                    {
                        try
                        {
                            await service.ExecuteAsync(c, ct);
                            _logger.LogInformation("ETL executed for configuration {Id}", c);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "ETL execution failed for configuration {Id}", c);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Worker loop error");
                }
                await Task.Delay(TimeSpan.FromSeconds(30), ct);  // 30 sec = near live
            }
        }
    }
}
