using LiteDB;

namespace MeterReadingDataSqlDumper
{
    public class Worker : BackgroundService
    {
        private const int BatchSize = 1000;
        private static readonly TimeSpan ConfigRefreshInterval = TimeSpan.FromMinutes(1);

        private readonly ILogger<Worker> _logger;
        private readonly QueryDependency _query;

        public Worker(ILogger<Worker> logger, QueryDependency query)
        {
            _logger = logger;
            _query = query;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Starting LiteDB -> SQL transfer");

            var lastConfigLoad = DateTime.MinValue;

            while (!stoppingToken.IsCancellationRequested)
            {
                int processed = 0;

                try
                {
                    // Reload collector list periodically so new collectors are picked up
                    if (DateTime.UtcNow - lastConfigLoad > ConfigRefreshInterval)
                    {
                        await _query.FillTagsData(stoppingToken);
                        lastConfigLoad = DateTime.UtcNow;
                    }

                    var configs = _query.GetCollectorConfigs();

                    foreach (var config in configs)
                    {
                        stoppingToken.ThrowIfCancellationRequested();

                        try
                        {
                            processed += await ProcessCollectorAsync(config, stoppingToken);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            // One failing collector must not block the others
                            _logger.LogError(ex, "Collector {Name}({Id}): transfer failed.",
                                config.CollectorName, config.CollectorId);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Transfer loop error.");
                }

                if (processed == 0)
                {
                    try { await Task.Delay(2000, stoppingToken); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        // Moves one batch: LiteDB file (CollectorName+CollectorId) -> dbo.AlarmEvents_{CollectorId}
        private async Task<int> ProcessCollectorAsync(CollectorConfigDTO config, CancellationToken token)
        {
            var file = LiteDBService.GetCollectorDbFilePath(config.CollectorName, config.CollectorId);

            // Don't let LiteDB create an empty file for a collector that hasn't written yet
            if (!File.Exists(file))
                return 0;

            using var db = new LiteDatabase(LiteDBService.BuildConnectionString(file));
            var collection = db.GetCollection<AlarmEvent>(LiteDBService.CollectionName);

            var batch = collection.Query()
                                  .Where(p => p.Inserted != true)
                                  .Limit(BatchSize)
                                  .ToList();

            if (batch.Count == 0)
                return 0;

            await _query.InsertAlarmsAsync(config.CollectorName,config.CollectorId, batch, token);

            // Only reached if SQL commit succeeded -> remove from LiteDB
            foreach (var item in batch)
                collection.Delete(item.id);

            _logger.LogInformation("Collector {Name}({Id}): moved {Count} rows to {Table}.",
                config.CollectorName, config.CollectorId, batch.Count,
                QueryDependency.TableName(config.CollectorName,config.CollectorId));

            return batch.Count;
        }
    }
}