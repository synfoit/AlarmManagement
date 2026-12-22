using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.Collector
{
    public interface ICollectorConfigurationService
    {
        Task<CollectorConfiguration> CreateAsync(CollectorConfigurationCreateDto dto);
        Task<CollectorConfiguration?> GetByIdAsync(int collectorId);

        Task<IEnumerable<CollectorConfigurationData>> GetAllDataAsync(bool includeInactive = false);
        Task<IEnumerable<CollectorConfiguration>> GetAllAsync(bool includeInactive = false);
        Task<CollectorConfiguration> UpdateAsync(int collectorId, CollectorConfigurationUpdateDto dto);
        Task DeactivateAsync(int collectorId);
        Task HardDeleteAsync(int collectorId);       
        Task<List<ColumnInfo>> GetRowTableColumns(int collectorId);
        Task<string> SelectStatement(int id);
        Task<(bool Success, string Message)> TestConnectionAsync(int id);
        int getCollectorNo(int collectorId);
        Task CopyDataToSqlDestination(
        
        int collectorId,
        string collectorName, string selectQuery);
        Task<List<int>> GetUnmatchedCollectorsAsync();
        Task<ArchiveConfigDto?> GetArchiveConfigByCollectorIdAsync(int collectorId);
        Task<int> CopyDataToSqlDestination(
           int collectorId,
           string collectorName,
           string baseQuery,      // built on the server, e.g. "SELECT * FROM dbo.Alarms"
           string keyColumn);     // e.g. "AlarmId" (must be validated/whitelisted)
    }
}
