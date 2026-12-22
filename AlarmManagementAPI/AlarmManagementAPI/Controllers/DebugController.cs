using AlarmManagementAPI.Models;
using AlarmManagementAPI.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DebugController : ControllerBase
    {
        private readonly IHubContext<AlarmHub> _hubContext;
        private readonly IHubContext<NotificationHub> _hub;
        string _connStr;
        public DebugController(IHubContext<AlarmHub> hubContext, IConfiguration config, IHubContext<NotificationHub> hub)
        {
            _hubContext = hubContext;
            _hub = hub;
            _connStr = config.GetConnectionString("DefaultConnection")!;
        }

        // POST /api/debug/broadcast-test
        [HttpPost("broadcast-test")]
        public async Task<IActionResult> BroadcastTest()
        {
            var payload = new { Message = "Test broadcast", SentAt = DateTime.Now };
            await _hubContext.Clients.All.SendAsync("SummaryUpdated", payload);
            return Ok(new { status = "sent", payload });
        }



        [HttpGet]
        public async Task<IActionResult> Get(
        string table, int top = 500, bool? criticalOnly = true,
        bool? activeOnly = null, bool? acked = null, string? search = null)
        {
            var rows = new List<Dictionary<string, object?>>();

            await using var conn = new SqlConnection(_connStr);
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("dbo.sp_GetAlarms_Collector1", conn)
            { CommandType = CommandType.StoredProcedure };

            cmd.Parameters.AddWithValue("@TableName", table);
            cmd.Parameters.AddWithValue("@Top", top);
            cmd.Parameters.AddWithValue("@CriticalOnly", (object?)criticalOnly ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ActiveOnly", (object?)activeOnly ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@AckedFilter", (object?)acked ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Search", (object?)search ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < r.FieldCount; i++)
                {
                    var name = r.GetName(i);
                    // PascalCase -> camelCase so React sees sourceName, isCritical, etc.
                    name = char.ToLowerInvariant(name[0]) + name[1..];
                    row[name] = r.IsDBNull(i) ? null : r.GetValue(i);
                }
                rows.Add(row);
            }
            return Ok(rows);
        }



        [HttpGet("claim")]
        public async Task<IActionResult> GetDataClaim(
       CancellationToken ct)
        {
            const string ClaimSql = @"
            UPDATE TOP (@Batch) dbo.AlarmNotifications
            SET Processed = 1
            OUTPUT inserted.Id,
                   inserted.SourceTable,
                   inserted.EventID,
                   inserted.CollectorId,
                   inserted.SourceName,
                   inserted.ServerName,
                   inserted.EventTimeStamp,
                   inserted.Severity,
                   inserted.Priority,
                   inserted.[Message],
                   inserted.ConditionName,
                   inserted.SubConditionName,
                   inserted.AlarmClass,
                   inserted.Active,
                   inserted.Acked
            WHERE Processed = 1;";

            var list = new List<CriticalAlarmDto>();

            await using var conn = new SqlConnection(_connStr);
            await conn.OpenAsync(ct);

            await using var cmd = new SqlCommand(ClaimSql, conn);

            cmd.Parameters.Add("@Batch", SqlDbType.Int).Value = 200;

            await using var reader = await cmd.ExecuteReaderAsync(ct);

            while (await reader.ReadAsync(ct))
            {
                list.Add(new CriticalAlarmDto(
                    Id: reader.GetInt64(reader.GetOrdinal("Id")),
                    SourceTable: reader.GetString(reader.GetOrdinal("SourceTable")),
                    EventId: Get<long>(reader, "EventID"),
                    CollectorId: Get<int>(reader, "CollectorId"),
                    SourceName: GetStr(reader, "SourceName"),
                    ServerName: GetStr(reader, "ServerName"),
                    EventTimeStamp: Get<DateTime>(reader, "EventTimeStamp"),
                    Severity: Get<int>(reader, "Severity"),
                    Priority: GetStr(reader, "Priority"),
                    Message: GetStr(reader, "Message"),
                    ConditionName: GetStr(reader, "ConditionName"),
                    SubConditionName: GetStr(reader, "SubConditionName"),
                    AlarmClass: GetStr(reader, "AlarmClass"),
                    Active: Get<bool>(reader, "Active"),
                    Acked: Get<bool>(reader, "Acked")
                ));
            }

            return Ok(new
            {
                success = true,
                count = list.Count,
                data = list
            });
        }

        private static string? GetStr(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);

            return reader.IsDBNull(ordinal)
                ? null
                : Convert.ToString(reader.GetValue(ordinal));
        }

        private static T? Get<T>(SqlDataReader reader, string column)
            where T : struct
        {
            int ordinal = reader.GetOrdinal(column);

            if (reader.IsDBNull(ordinal))
                return null;

            return (T)Convert.ChangeType(
                reader.GetValue(ordinal),
                typeof(T));
        }



        
     

        [HttpGet("all")]
        public async Task<IActionResult> All()
        {
            await _hub.Clients.All.SendAsync("CriticalAlarm",
                new { sourceTable = "ConnectorRockwellDB_11", sourceName = "TEST", message = "hello", eventId = 1 });
            return Ok();
        }

        [HttpGet("group/{table}")]
        public async Task<IActionResult> Group(string table)
        {
            await _hub.Clients.Group($"{table}").SendAsync("CriticalAlarm",
                new { sourceTable = table, sourceName = "TEST", message = "hello group", eventId = 2 });
            return Ok();
        }
    }


}
