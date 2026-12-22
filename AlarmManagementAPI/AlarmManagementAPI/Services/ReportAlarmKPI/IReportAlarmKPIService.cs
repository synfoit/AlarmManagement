using AlarmManagementAPI.Models;
using System.Data;
using static AlarmManagementAPI.Models.AlarmRateReport;

namespace AlarmManagementAPI.Services.ReportAlarmKPI
{
    public interface IReportAlarmKPIService

    {
        Task<AlarmRateReportResponse> GetAlarmRatePerHourAsync(AlarmReportRequest request, CancellationToken ct = default);
        Task<BadActorReportResult> GetTopBadActorsAsync(AlarmReportRequest request, CancellationToken ct = default);
        Task<List<PlantHierarchyDto>> GetPlantAreaConsoleAsync();
        Task<ChatteringAlarmReport> GetChatteringAlarmReportAsync(AlarmReportRequest request);

        Task<StaleAlarmReportResponse> GetStaleAlarmReportAsync(
           AlarmReportRequest request,
           CancellationToken cancellationToken = default);




        Task<IReadOnlyList<AlarmFloodHierarchyResponse>>
           GetAlarmFloodByHierarchyAsync(
               AlarmReportRequest request,
               CancellationToken ct = default);

        Task<IReadOnlyList<AlarmFloodListResponse>>
            GetAlarmFloodListAsync(
                AlarmReportRequest request,
                CancellationToken ct = default);

        Task<AlarmFloodReportResponse> GetAlarmFloodReportAsync(
    AlarmReportRequest request,
    CancellationToken ct = default);



        Task<IReadOnlyList<AlarmPriorityReportResponse>>
       GetAlarmPriorityReportAsync(
           AlarmReportRequest request,
           CancellationToken ct = default);


        Task<IReadOnlyList<AlarmEventDetailResponse>>
         GetAlarmEventDetailsAsync(
             AlarmReportRequest request,
             CancellationToken ct = default);
    }
}
