using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.Collector
{
    public interface ICollectorService 
    {
        Task<IEnumerable<SQLServerConfiguration>> GetAllAsync();
        Task<SQLServerConfiguration?> GetByIdAsync(int id);
        Task<SQLServerConfiguration> AddOrUpdateAsync(SQLServerConfiguration config);
        Task<string> SelectStatement(int id);
        Task<bool> DeleteAsync(int id);
        Task<(bool Success, string Message)> TestConnectionAsync(SQLServerConfiguration config);
        //Task<List<RawAlarmEvent>> CollectAndFormatAsync(int collectorId);
        Task<List<ColumnInfo>> GetSourceColumns(int collectorId);

        Task<List<ColumnInfo>> GetDestinationTableColumns();

        Task<int>  SaveCollectorFieldMapping(List<CollectorFieldMapping> mappingDto);
    }
}