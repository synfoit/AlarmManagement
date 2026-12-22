
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Models;
namespace AlarmManagementAPI.Services.AlarmKPI
{
    public interface IAlarmKpiService
    {
        Task<AlarmKpiResponseDto> GetAlarmKpiAsync(
            DateTime fromDate,
            DateTime toDate,
            int standingMinutes = 30,
            int chatteringWindowMinutes = 10,
            int chatteringMinChanges = 5,
            int topBadActors = 10);

        Task<AlarmKPIResponse> GetAlarmKPIAsync(
           DateTime selectedDate, int CollectorId, string CollectorName);

        Task<AlarmRationalizationResponse>
            GetDashboardAsync(
                string DurationType, DateTime? StartDate, DateTime? EndDate, int CollectorId, string CollectorName);

        Task<ShiftWiseAlarmReport> GetShiftWiseAlarmSummaryASC(
        DateTime selectedDate, int CollectorId, string CollectorName);


      
    }
}
