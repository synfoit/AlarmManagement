using System.Data;
using System.Data.SqlClient;

namespace MeterReadingDataSqlDumper
{
    public class CollectorConfigDTO
    {
        public int CollectorId { get; set; }
        public string CollectorName { get; set; }
        public string ConnectionJson { get; set; }

        public int PollIntervalSeconds { get; set; }
    }
    public class QueryDependency
    {
        private readonly SqlConnection _conn;
        private readonly HashSet<int> _tablesReady = new();
                private readonly IConfiguration _configuration;
        private readonly string _cs;
        public QueryDependency(SqlConnection conn, IConfiguration configuration)
        {
            _conn = conn;
            _configuration = configuration;
            _cs = _configuration.GetConnectionString("DriveDetailDataSource");

        }

        // One SQL table per collector, e.g. dbo.AlarmEvents_1
        // CollectorId is an int, so the name is safe to use in SQL text.
        public static string TableName(string collectorName,int collectorId) => $"{collectorName}_Row_{collectorId}";

        private async Task EnsureOpenAsync(CancellationToken token)
        {
            if (_conn.State == ConnectionState.Broken)
                _conn.Close();

            if (_conn.State == ConnectionState.Closed)
                await _conn.OpenAsync(token);
        }

        // Creates dbo.AlarmEvents_{id} if it does not exist
        public async Task EnsureTableAsync(string collectorName,int collectorId, CancellationToken token)
        {
            if (_tablesReady.Contains(collectorId))
                return;

            await EnsureOpenAsync(token);

            var table = TableName(collectorName,collectorId);

            var sql = $@"
IF OBJECT_ID(N'dbo.{table}', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[{table}]
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        EventID       UNIQUEIDENTIFIER NOT NULL,
        CollectorId       INT            NOT NULL,
        SourceName        NVARCHAR(255)  NULL,
        ServerName        NVARCHAR(255)  NULL,
        EventTimeStamp    DATETIME2(3)   NOT NULL,
        Priority          INT            NULL,
        Severity          INT            NULL,
        Message           NVARCHAR(MAX)  NULL,
        ConditionName     NVARCHAR(255)  NULL,
        SubConditionName  NVARCHAR(255)  NULL,
        AlarmClass        NVARCHAR(50)   NULL,
        Active            BIT            NOT NULL,
        Acked             BIT            NOT NULL,
        InsertedAt        DATETIME2(3)   NOT NULL DEFAULT SYSDATETIME()
    );

    CREATE INDEX [IX_{table}_EventTimeStamp] ON dbo.[{table}] (EventTimeStamp);
    CREATE INDEX [IX_{table}_SourceName]     ON dbo.[{table}] (SourceName);
END";

            await using var cmd = new SqlCommand(sql, _conn);
            await cmd.ExecuteNonQueryAsync(token);

            _tablesReady.Add(collectorId);
            Console.WriteLine($"Table dbo.{table} is ready.");
        }

        // Inserts the whole batch in one transaction (all or nothing).
        // Throws on failure, so the caller keeps the rows in LiteDB and retries.
        public async Task InsertAlarmsAsync(string collectorName,
            int collectorId,
            List<AlarmEvent> alarms,
            CancellationToken token)
        {
            if (alarms.Count == 0)
                return;

            await EnsureTableAsync(collectorName,collectorId, token);
            await EnsureOpenAsync(token);

            var table = TableName(collectorName,collectorId);

            var sql = $@"
INSERT INTO dbo.[{table}]
    (EventID,CollectorId, SourceName, ServerName, EventTimeStamp, Priority, Severity,
     Message, ConditionName, SubConditionName, AlarmClass, Active, Acked)
VALUES
    (@EventID, @CollectorId, @SourceName, @ServerName, @EventTimeStamp, @Priority, @Severity,
     @Message, @ConditionName, @SubConditionName, @AlarmClass, @Active, @Acked);";

            using var tx = _conn.BeginTransaction();

            try
            {
                await using var cmd = new SqlCommand(sql, _conn, tx);
                var pEventId = cmd.Parameters.Add("@EventID", SqlDbType.UniqueIdentifier);
                var pCollector = cmd.Parameters.Add("@CollectorId", SqlDbType.Int);
                var pSource = cmd.Parameters.Add("@SourceName", SqlDbType.NVarChar, 255);
                var pServer = cmd.Parameters.Add("@ServerName", SqlDbType.NVarChar, 255);
                var pTime = cmd.Parameters.Add("@EventTimeStamp", SqlDbType.DateTime2);
                var pPriority = cmd.Parameters.Add("@Priority", SqlDbType.Int);
                var pSeverity = cmd.Parameters.Add("@Severity", SqlDbType.Int);
                var pMessage = cmd.Parameters.Add("@Message", SqlDbType.NVarChar, -1);
                var pCondition = cmd.Parameters.Add("@ConditionName", SqlDbType.NVarChar, 255);
                var pSubCond = cmd.Parameters.Add("@SubConditionName", SqlDbType.NVarChar, 255);
                var pClass = cmd.Parameters.Add("@AlarmClass", SqlDbType.NVarChar, 50);
                var pActive = cmd.Parameters.Add("@Active", SqlDbType.Bit);
                var pAcked = cmd.Parameters.Add("@Acked", SqlDbType.Bit);

                foreach (var a in alarms)
                {
                    pEventId.Value = a.EventID;
                    pCollector.Value = collectorId;
                    pSource.Value = (object?)a.SourceName ?? DBNull.Value;
                    pServer.Value = (object?)a.ServerName ?? DBNull.Value;
                    pTime.Value = a.EventTimeStamp;
                    pPriority.Value = (object?)a.Priority ?? DBNull.Value;
                    pSeverity.Value = (object?)a.Severity ?? DBNull.Value;
                    pMessage.Value = (object?)a.Message ?? DBNull.Value;
                    pCondition.Value = (object?)a.ConditionName ?? DBNull.Value;
                    pSubCond.Value = (object?)a.SubConditionName ?? DBNull.Value;
                    pClass.Value = (object?)a.AlarmClass ?? DBNull.Value;
                    pActive.Value = a.Active;
                    pAcked.Value = a.Acked;

                    await cmd.ExecuteNonQueryAsync(token);
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }


        private List<CollectorConfigDTO> OpcConnectionString = new();

        public List<CollectorConfigDTO> GetCollectorConfigs()
        {
            return OpcConnectionString;
        }
        public async Task FillTagsData(CancellationToken stoppingToken)
        {
            try
            {
                OpcConnectionString = new List<CollectorConfigDTO>();

                await using var conn = new SqlConnection(_cs);
                await conn.OpenAsync(stoppingToken);

                string sqlQuery = await File.ReadAllTextAsync(
                    "TagsSQLQuery.txt",
                    stoppingToken);

                await using var command = new SqlCommand(sqlQuery, conn);

                await using var reader = await command.ExecuteReaderAsync(
                    stoppingToken);

                int collectorIdOrdinal =
                    reader.GetOrdinal("CollectorId");

                int collectorNameOrdinal =
                    reader.GetOrdinal("CollectorName");

                int connectionJsonOrdinal =
                    reader.GetOrdinal("ConnectionJson");

                while (await reader.ReadAsync(stoppingToken))
                {
                    var collectorConfigDTO = new CollectorConfigDTO
                    {
                        CollectorId = reader.IsDBNull(collectorIdOrdinal)
                            ? 0
                            : reader.GetInt32(collectorIdOrdinal),

                        CollectorName = reader.IsDBNull(collectorNameOrdinal)
                            ? string.Empty
                            : reader.GetString(collectorNameOrdinal),

                        ConnectionJson = reader.IsDBNull(connectionJsonOrdinal)
                            ? string.Empty
                            : reader.GetString(connectionJsonOrdinal)
                    };

                    OpcConnectionString.Add(collectorConfigDTO);
                }

                Console.WriteLine(
                    $"Loaded {OpcConnectionString.Count} collector configurations.");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("FillTagsData cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FillTagsData Error: {ex}");
            }
        }
    }
}