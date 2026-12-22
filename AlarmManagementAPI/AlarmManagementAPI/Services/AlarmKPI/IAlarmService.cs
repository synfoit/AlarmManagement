using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.AlarmKPI
{
    public interface IAlarmService
    {
        Task<bool> CollectorExistsAsync(string collectorName, int id, CancellationToken ct);
        Task<IReadOnlyList<AlarmEvent>> GetAlarmsAsync(AlarmQuery query, CancellationToken ct = default);
       
    }
}
