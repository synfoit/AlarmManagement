using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using Dapper;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace AlarmManagementAPI.Services.AlarmKPI;
public class AlarmService : IAlarmService
{
    private readonly IDbConnection _connection;
    private readonly ILogger<AlarmService> _logger;
    private readonly ApplicationDbContext _db;
    private readonly ICollectorConfigurationService _configurationRepository;
    public AlarmService(ICollectorConfigurationService configurationService, ApplicationDbContext applicationDbContext,IDbConnection connection, ILogger<AlarmService> logger)
    {
        _configurationRepository = configurationService;
        _db = applicationDbContext;
        _connection = connection;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AlarmEvent>> GetAlarmsAsync(
    AlarmQuery query,
    CancellationToken ct = default)
    {
        int collectorNo = _configurationRepository.getCollectorNo(query.CollectorId);
        string tableName = $"Collector_{collectorNo}";
        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("@TableName", tableName);
            parameters.Add("@CollectorId", query.CollectorId);
            parameters.Add("@Top", query.Top);
            parameters.Add("@ActiveOnly", query.ActiveOnly);
            parameters.Add("@AckedFilter", query.AckedFilter);
            parameters.Add(
                "@Search",
                string.IsNullOrWhiteSpace(query.Search) ? null : query.Search
            );
            parameters.Add("@SortBy", query.SortBy);

            var command = new CommandDefinition(
                "dbo.sp_GetAlarms_Collector1",
                parameters,
                commandTimeout:1200,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct
            );

            var result = await _connection.QueryAsync<AlarmEvent>(command);

            return result.AsList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetAlarmsAsync: {ex.Message}");
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");

            throw;
        }
    }
    public async Task<IReadOnlyList<AlarmEvent>> GetAlarmsCollectorAsync(
    AlarmQuery query,
    CancellationToken ct = default)
    {
        try
        {
            var parameters = new DynamicParameters();

            parameters.Add("@Top", query.Top);
            parameters.Add("@ActiveOnly", query.ActiveOnly);
            parameters.Add("@AckedFilter", query.AckedFilter);
            parameters.Add(
                "@Search",
                string.IsNullOrWhiteSpace(query.Search) ? null : query.Search
            );
            parameters.Add("@SortBy", query.SortBy);

            var command = new CommandDefinition(
                "dbo.sp_GetAlarms_Collector2",
                parameters,
                commandTimeout: 1200,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct
            );

            var result = await _connection.QueryAsync<AlarmEvent>(command);

            return result.AsList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetAlarmsAsync: {ex.Message}");
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");

            throw;
        }
    }
    public async Task<AlarmSummary> GetSummaryAsync(CancellationToken ct = default)
    {
       

        var command = new CommandDefinition(
            "dbo.sp_GetAlarmSummary",
            commandTimeout: 1200,
            commandType: CommandType.StoredProcedure,
            cancellationToken: ct);

        var summary = await _connection.QuerySingleOrDefaultAsync<AlarmSummary>(command);
        return summary ?? new AlarmSummary();
    }



    public Task<bool> CollectorExistsAsync(string name, int id, CancellationToken ct) =>
    _db.CollectorConfiguration.AnyAsync(c => c.CollectorName == name && c.CollectorId == id, ct);
}
