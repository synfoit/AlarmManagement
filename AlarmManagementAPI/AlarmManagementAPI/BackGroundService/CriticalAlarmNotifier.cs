using AlarmManagementAPI.Models;
using AlarmManagementAPI.SignalR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;

public class CriticalAlarmNotifier : BackgroundService
{
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<CriticalAlarmNotifier> _log;
    private readonly string _connStr;
    private readonly int _pollMs;
    private readonly int _batchSize;
    private readonly int _cleanupDays;
    private DateTime _lastCleanup = DateTime.MinValue;

    public CriticalAlarmNotifier(
        IHubContext<NotificationHub> hub,
        IConfiguration config,
        ILogger<CriticalAlarmNotifier> log)
    {
        _hub = hub;
        _log = log;
        _connStr = config.GetConnectionString("DefaultConnection")!;
        _pollMs = config.GetValue("AlarmNotifier:PollIntervalMs", 1000);
        _batchSize = config.GetValue("AlarmNotifier:BatchSize", 200);
        _cleanupDays = config.GetValue("AlarmNotifier:CleanupAfterDays", 7);
    }

    // Claims unsent rows and marks them processed in ONE atomic statement,
    // so the same alarm is never sent twice.
    private const string ClaimSql = @"
        UPDATE TOP (@Batch) dbo.AlarmNotifications
        SET Processed = 1
        OUTPUT inserted.Id, inserted.SourceTable, inserted.EventID, inserted.CollectorId,
               inserted.SourceName, inserted.ServerName, inserted.EventTimeStamp,
               inserted.Severity, inserted.Priority, inserted.[Message],
               inserted.ConditionName, inserted.SubConditionName, inserted.AlarmClass,
               inserted.Active, inserted.Acked
        WHERE Processed = 0;";

    private const string CleanupSql = @"
        DELETE FROM dbo.AlarmNotifications
        WHERE Processed = 1 AND CreatedAt < DATEADD(DAY, -@Days, SYSUTCDATETIME());";

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _log.LogInformation("CriticalAlarmNotifier started");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var alarms = await ClaimAlarmsAsync(ct);

                foreach (var alarm in alarms)
                {
                    // Everyone gets every critical alarm:
                    await _hub.Clients.All.SendAsync("CriticalAlarm", alarm, ct);

                    // Or only users who joined that table's group:
                    //await _hub.Clients.Group($"{alarm.SourceTable}")
                    //                  .SendAsync("CriticalAlarm", alarm, ct);

                    _log.LogInformation("Sending alarm to group table-{T}", alarm.SourceTable);
                }

                if (DateTime.UtcNow - _lastCleanup > TimeSpan.FromHours(6))
                {
                    await CleanupAsync(ct);
                    _lastCleanup = DateTime.UtcNow;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "CriticalAlarmNotifier error");
                await Task.Delay(5000, ct); // back off on DB errors
            }

            try { await Task.Delay(_pollMs, ct); }
            catch (OperationCanceledException) { }
        }
    }

    private async Task<List<CriticalAlarmDto>> ClaimAlarmsAsync(CancellationToken ct)
    {
        var list = new List<CriticalAlarmDto>();

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand(ClaimSql, conn);
        cmd.Parameters.AddWithValue("@Batch", _batchSize);

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new CriticalAlarmDto(
                Id: r.GetInt64(r.GetOrdinal("Id")),
                SourceTable: r.GetString(r.GetOrdinal("SourceTable")),
                EventId: Get<long>(r, "EventID"),
                CollectorId: Get<int>(r, "CollectorId"),
                SourceName: GetStr(r, "SourceName"),
                ServerName: GetStr(r, "ServerName"),
                EventTimeStamp: Get<DateTime>(r, "EventTimeStamp"),
                Severity: Get<int>(r, "Severity"),
                Priority: GetStr(r, "Priority"),
                Message: GetStr(r, "Message"),
                ConditionName: GetStr(r, "ConditionName"),
                SubConditionName: GetStr(r, "SubConditionName"),
                AlarmClass: GetStr(r, "AlarmClass"),
                Active: Get<bool>(r, "Active"),
                Acked: Get<bool>(r, "Acked")));
        }
        return list;
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(CleanupSql, conn);
        cmd.Parameters.AddWithValue("@Days", _cleanupDays);
        var n = await cmd.ExecuteNonQueryAsync(ct);
        if (n > 0) _log.LogInformation("Cleaned {Count} old notifications", n);
    }

    // Reader helpers (safe against NULL and int/bigint differences)
    private static string? GetStr(SqlDataReader r, string col)
    {
        var o = r.GetOrdinal(col);
        return r.IsDBNull(o) ? null : r.GetString(o);
    }

    private static T? Get<T>(SqlDataReader r, string col) where T : struct
    {
        var o = r.GetOrdinal(col);
        if (r.IsDBNull(o)) return null;
        return (T)Convert.ChangeType(r.GetValue(o), typeof(T));
    }
}