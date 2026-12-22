using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Services.Collector;
using System.Text.Json;
using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.BackGroundService
{
    public class ArchiveWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ArchiveWorker> _logger;

        public ArchiveWorker(IServiceScopeFactory scopeFactory, ILogger<ArchiveWorker> logger)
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
                    var service = scope.ServiceProvider.GetRequiredService<ICollectorConfigurationService>();

                    // loop over all configured collectors
                    foreach (var c in await service.GetAllAsync())
                    {
                        try
                        {
                            ArchiveConfigDto? archiveConfig = await service.GetArchiveConfigByCollectorIdAsync(c.CollectorId);
                            if (archiveConfig == null)
                            {
                                _logger.LogWarning("No archive configuration found for collector {Id}", c.CollectorId);
                                continue;
                            }

                            string sql = archiveConfig.TableQuery;

                            var connectionDetails = JsonSerializer.Deserialize<SQLServerConfigDto>(c.ConnectionJson);


                            int n = await service.CopyDataToSqlDestination(
                                c.CollectorId, c.CollectorName, sql, connectionDetails.SourceKeyColumn);

                            _logger.LogInformation("Collector {Id}: {N} new rows", c.CollectorId, n);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Archive failed for collector {Id}", c.CollectorId);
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
