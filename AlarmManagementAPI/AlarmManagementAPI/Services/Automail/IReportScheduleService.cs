using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.Automail
{
    public interface IReportScheduleService
    {
        Task<ReportScheduleResponse> GenerateReportAsync(
            AlarmAutoReportRequest request,
            CancellationToken ct = default);
    }
}
