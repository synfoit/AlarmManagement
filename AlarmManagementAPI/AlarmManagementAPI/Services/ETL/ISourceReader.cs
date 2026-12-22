using AlarmManagementAPI.Dtos;

namespace AlarmManagementAPI.Services.ETL;
    

public interface ISourceReader
{
    Task<IReadOnlyList<SourceColumnDto>> GetSchemaAsync(
        int collectorId,
        string table,
        CancellationToken cancellationToken = default);

    Task<List<Dictionary<string, object?>>> ReadAsync(
        int collectorId,        
        string table,
        int limit,
        CancellationToken cancellationToken = default);
}
