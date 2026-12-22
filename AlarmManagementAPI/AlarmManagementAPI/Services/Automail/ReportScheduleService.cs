using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.ReportAlarmKPI;

namespace AlarmManagementAPI.Services.Automail
{
    public class ReportScheduleService : IReportScheduleService
    {
        private readonly IConfiguration _configuration;
        private readonly IReportAlarmKPIService _alarmEventService;
        private readonly IPlaywrightReportService _playwrightReportService;
        private readonly ILogger<ReportScheduleService> _logger;

        public ReportScheduleService(
            IConfiguration configuration,
            IReportAlarmKPIService alarmEventService,
            IPlaywrightReportService playwrightReportService,
            ILogger<ReportScheduleService> logger)
        {
            _configuration = configuration;
            _alarmEventService = alarmEventService;
            _playwrightReportService = playwrightReportService;
            _logger = logger;
        }

        public async Task<ReportScheduleResponse> GenerateReportAsync(
    AlarmAutoReportRequest request,
    CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.StartDate == default)
                throw new ArgumentException("StartDate is required.");

            var endDate = request.EndDate ?? request.StartDate.AddDays(1);
            if (endDate <= request.StartDate)
                throw new ArgumentException("EndDate must be greater than StartDate.");

            var reportType = string.IsNullOrWhiteSpace(request.ReportType)
                ? "allTagReport"
                : request.ReportType;

            _logger.LogInformation(
                "Generating {ReportType}. Start: {StartDate}, End: {EndDate}, Collector: {CollectorId}",
                reportType, request.StartDate, endDate, request.CollectionId);

            // 1. Data
            var alarms = 2;

            // 2. Config
            var reportBaseUrl = _configuration["AlarmReport:ReportBaseUrl"];
            if (string.IsNullOrWhiteSpace(reportBaseUrl))
                throw new InvalidOperationException("AlarmReport:ReportBaseUrl is not configured.");

            var user = _configuration["AlarmReport:Username"];
            var pass = _configuration["AlarmReport:Password"];
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                throw new InvalidOperationException(
                    "AlarmReport:Username / AlarmReport:Password are not configured.");

            var loginUrl = _configuration["AlarmReport:LoginUrl"];

            var baseOutputFolder = _configuration["AlarmReport:OutputFolder"];
            if (string.IsNullOrWhiteSpace(baseOutputFolder))
                baseOutputFolder = Path.Combine(AppContext.BaseDirectory, "Reports");

            // Reports/2025-01-31/<CollectorName>/
            var outputFolder = Path.Combine(
                baseOutputFolder,                
                Sanitize(request.CollectionName ?? request.CollectionId.ToString()),Sanitize(request.ReportName ?? reportType)
            );

            Directory.CreateDirectory(outputFolder);

            // 3. URL
            var queryParameters = new Dictionary<string, string?>
            {
                ["reportType"] = reportType,
                ["collectorId"] = request.CollectionId.ToString(),
                ["collectorName"] = request.CollectionName,
                ["periodType"] = "daily",
                ["startDate"] = request.StartDate.ToString("yyyy-MM-dd"),
                ["endDate"] = endDate.ToString("yyyy-MM-dd"),
                ["plantId"] = request.PlantId?.ToString(),
                ["areaId"] = request.AreaId?.ToString(),
                ["consoleId"] = request.ConsoleId?.ToString(),
                ["autoExport"] = "true"
            };

            var queryString = string.Join("&",
                queryParameters
                    .Where(x => !string.IsNullOrWhiteSpace(x.Value))
                    .Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value!)}"));

            var reportUrl = $"{reportBaseUrl}?{queryString}";
            _logger.LogInformation("Report URL: {ReportUrl}", reportUrl);

            // 4. Unique filename per report + collector
            var fileName =
                $"{request.StartDate:yyyy-MM-dd}.pdf";

            var outputFile = Path.Combine(outputFolder, fileName);

            // 5. PDF
            var generatedFile = await _playwrightReportService.GeneratePdfAsync(
                reportUrl, outputFile, user, pass, loginUrl, ct);

            return new ReportScheduleResponse
            {
                Success = true,
                Message = "Alarm report generated successfully.",
                FilePath = generatedFile,
                GeneratedAt = DateTime.Now,
                AlarmCount = alarms
            };
        }

        private static string Sanitize(string value)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                value = value.Replace(c, '_');
            return value.Trim();
        }
    }
}