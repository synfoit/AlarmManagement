using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Repository
{
    public interface IAlarmKPIRepository
    {
        Task<AlarmKPIResponse> GetAlarmKPIAsync(
            DateTime selectedDate, int CollectorId, string CollectorName);

        Task<AlarmRationalizationResponse>
           GetDashboardAsync(
               string DurationType, DateTime? StartDate, DateTime? EndDate, int CollectorId, string CollectorName);


        Task<ShiftWiseAlarmReport> GetShiftWiseAlarmSummary(
        DateTime selectedDate, int CollectorId, string CollectorName);
    }
}
