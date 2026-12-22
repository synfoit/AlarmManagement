namespace AlarmManagementAPI.Services.Automail;
public interface IPlaywrightReportService
{
    Task<string> GeneratePdfAsync(
     string reportUrl,
     string outputFile,
     string username,
     string password,
     string? loginUrl = null,
     CancellationToken ct = default);
}
