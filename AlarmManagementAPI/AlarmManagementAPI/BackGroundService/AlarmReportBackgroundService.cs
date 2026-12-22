using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Automail;
using AlarmManagementAPI.Services.Collector;
using System.Collections.Generic;
namespace AlarmManagementAPI.BackGroundService
{
    public class AlarmReportBackgroundService
    : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly IConfiguration _configuration;

        private readonly ILogger<AlarmReportBackgroundService>
            _logger;
    
        private readonly SemaphoreSlim _lock =
            new(1, 1);
        public AlarmReportBackgroundService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<AlarmReportBackgroundService> logger
          )
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;   
            
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Alarm Report Background Worker started.");

            var runOnStartup =
                bool.TryParse(
                    _configuration[
                        "AlarmReport:RunOnStartup"],
                    out var startup)
                    && startup;

            if (runOnStartup)
            {
                try
                {
                    await GeneratePreviousDayReportAsync(
                        stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Startup alarm report generation failed.");
                }
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay =
                        CalculateDelayUntilNextRun();

                    _logger.LogInformation(
                        "Next alarm report will run in {Delay}.",
                        delay);

                    await Task.Delay(
                        delay,
                        stoppingToken);

                    if (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    await GeneratePreviousDayReportAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error in Alarm Report Background Worker.");

                    await Task.Delay(
                        TimeSpan.FromMinutes(5),
                        stoppingToken);
                }
            }

            _logger.LogInformation(
                "Alarm Report Background Worker stopped.");
        }

        private TimeSpan CalculateDelayUntilNextRun()
        {
            var configuredTime =
                _configuration[
                    "AlarmReport:RunAt"];

            var runAt =
                TimeSpan.TryParse(
                    configuredTime,
                    out var parsedTime)
                    ? parsedTime
                    : new TimeSpan(7, 0, 0);

            var now = DateTime.Now;

            var nextRun =
                now.Date.Add(runAt);

            if (nextRun <= now)
            {
                nextRun =
                    nextRun.AddDays(1);
            }

            return nextRun - now;
        }

        private async Task GeneratePreviousDayReportAsync(CancellationToken ct)
        {
            if (!await _lock.WaitAsync(0, ct))
            {
                _logger.LogWarning("Report generation already running.");
                return;
            }

            try
            {
                var startDate = DateTime.Today.AddDays(-1);
                var endDate = DateTime.Today;

                var plantId = GetNullableInt("AlarmReport:PlantId");
                var areaId = GetNullableInt("AlarmReport:AreaId");
                var consoleId = GetNullableInt("AlarmReport:ConsoleId");

                _logger.LogInformation(
                    "Generating previous-day reports: {StartDate} - {EndDate}", startDate, endDate);

                using var scope = _scopeFactory.CreateScope();
                var sp = scope.ServiceProvider;

                var service = sp.GetRequiredService<IReportScheduleService>();
                var CollectorConfigurationService = sp.GetRequiredService<CollectorConfigurationService>();
                var autoMailService = sp.GetRequiredService<AutoMailService>();

                var collectors = (await CollectorConfigurationService.GetAllDataAsync()).ToList();
                var reportList = autoMailService.GetReportList();

                int success = 0, failed = 0;

                foreach (var collector in collectors)
                {
                    ct.ThrowIfCancellationRequested();

                    _logger.LogInformation(
                        "Collector: {CollectorId} - {CollectorName}",
                        collector.CollectorId, collector.CollectorName);

                    for (int i = 0; i < reportList.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        var report = reportList[i];

                        _logger.LogInformation(
                            "Generating report {Index}/{Total}: {ReportName} (Collector {CollectorId})",
                            i + 1, reportList.Count, report.ReportName, collector.CollectorId);

                        try
                        {
                            var request = new AlarmAutoReportRequest
                            {
                                StartDate = startDate,
                                EndDate = endDate,
                                PlantId = plantId,
                                AreaId = areaId,
                                ConsoleId = consoleId,
                                CollectionId = collector.CollectorId,
                                CollectionName = collector.CollectorName,
                                ReportType = report.ReportName,   // <-- use the report's own type
                                ReportName = report.ReportName
                            };

                            var result = await service.GenerateReportAsync(request, ct);

                            success++;
                            _logger.LogInformation(
                                "Report generated. Collector: {CollectorId}, Report: {ReportName}, File: {FilePath}",
                                collector.CollectorId, report.ReportName, result.FilePath);
                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            // One failed report must not stop the others
                            failed++;
                            _logger.LogError(ex,
                                "Failed report {ReportName} for Collector {CollectorId}",
                                report.ReportName, collector.CollectorId);
                        }
                    }
                }

                _logger.LogInformation(
                    "Report run finished. Success: {Success}, Failed: {Failed}", success, failed);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Report generation cancelled.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate previous-day reports.");
            }
            finally
            {
                _lock.Release();
            }
        }

        private int? GetNullableInt(string key)
        {
            var value =
                _configuration[key];

            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (int.TryParse(
                value,
                out var result))
            {
                return result;
            }

            _logger.LogWarning(
                "Invalid integer configuration: {Key}={Value}",
                key,
                value);

            return null;
        }

        public override void Dispose()
        {
            _lock.Dispose();

            base.Dispose();
        }
    }
}
