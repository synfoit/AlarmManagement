using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Repository;
using Dapper;
using Npgsql;
using NpgsqlTypes;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AlarmManagementAPI.Services.Collector
{
    public class CollectorConfigurationService : ICollectorConfigurationService
    {
        private readonly ICollectorConfigurationRepository _repository;
        private readonly DestinationDbContext _destinationDbContext;
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _postgresConnectionString;
        private readonly string destinationConnection;
        public CollectorConfigurationService(ICollectorConfigurationRepository repository, IHttpContextAccessor httpContextAccessor,  IConfiguration configuration, ApplicationDbContext applicationDbContext)
        {
            _repository = repository;
            _postgresConnectionString = configuration["PostgreSQL:ConnectionString"];
            _applicationDbContext = applicationDbContext;
            destinationConnection = configuration.GetConnectionString("SynfoAlarmConfiguration");
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<CollectorConfiguration> CreateAsync(CollectorConfigurationCreateDto dto)
        {
            Validate(dto);
            if (await _repository.IsCollectorNoExistsAsync(dto.CollectorNo))
                throw new InvalidOperationException($"CollectorNo {dto.CollectorNo} already exists.");

            int userId = Convert.ToInt32(
               _httpContextAccessor.HttpContext?
                   .User.FindFirst("UserId")?.Value ?? "0");
            var config = new CollectorConfiguration
            {
                CollectorName = dto.CollectorName.Trim(),
                CollectorNo = dto.CollectorNo,
                SourceType = dto.SourceType,
                ConnectionJson = dto.ConnectionJson,
                PollIntervalSeconds = dto.PollIntervalSeconds,
                BatchSize = dto.BatchSize,
                IsActive = true,
                CreatedDateTime = DateTime.Now,
                CreatedBy = userId
            };

            config.CollectorId = await _repository.CreateAsync(config);
            return config;
        }

        public Task<CollectorConfiguration?> GetByIdAsync(int collectorId) =>
            _repository.GetByIdAsync(collectorId);

        public Task<IEnumerable<CollectorConfiguration>> GetAllAsync(bool includeInactive = false) =>
            _repository.GetAllAsync(includeInactive);


        public Task<IEnumerable<CollectorConfigurationData>> GetAllDataAsync(bool includeInactive = false) =>
           _repository.GetAllDataAsync(includeInactive);

        public async Task<CollectorConfiguration> UpdateAsync(int collectorId, CollectorConfigurationUpdateDto dto)
        {
            Validate(dto);

            var existing = await _repository.GetByIdAsync(collectorId)
                ?? throw new KeyNotFoundException($"CollectorId {collectorId} not found.");

            existing.CollectorName = dto.CollectorName.Trim();
            existing.CollectorNo = dto.CollectorNo;
            existing.SourceType = dto.SourceType;
            existing.ConnectionJson = dto.ConnectionJson;
            existing.PollIntervalSeconds = dto.PollIntervalSeconds;
            existing.BatchSize = dto.BatchSize;
            existing.IsActive = dto.IsActive;
                        existing.UpdatedDateTime = DateTime.Now;
            existing.UpdatedBy = Convert.ToInt32(
               _httpContextAccessor.HttpContext?
                   .User.FindFirst("UserId")?.Value ?? "0");
            var updated = await _repository.UpdateAsync(existing);
            if (!updated)
                throw new InvalidOperationException($"Update failed for CollectorId {collectorId}.");

            return existing;
        }

        public async Task DeactivateAsync(int collectorId)
        {
            int userId = Convert.ToInt32(
               _httpContextAccessor.HttpContext?
                   .User.FindFirst("UserId")?.Value ?? "0");

            var ok = await _repository.DeactivateAsync(collectorId, DateTime.Now, userId);
            if (!ok)
                throw new KeyNotFoundException($"CollectorId {collectorId} not found.");
        }

        public async Task HardDeleteAsync(int collectorId)
        {
            var ok = await _repository.HardDeleteAsync(collectorId);
            if (!ok)
                throw new KeyNotFoundException($"CollectorId {collectorId} not found.");
        }

        private static void Validate(CollectorConfigurationCreateDto dto)
        {


            // Poll-based source types must declare an interval; push-based ones shouldn't need it.
            var isPollBased = dto.SourceType is SourceType.SqlPoll or SourceType.Rest;
            if (isPollBased && (dto.PollIntervalSeconds is null || dto.PollIntervalSeconds <= 0))
                throw new ArgumentException(
                    $"PollIntervalSeconds is required and must be positive for SourceType '{dto.SourceType}'.");

            if (dto.BatchSize <= 0)
                throw new ArgumentException("BatchSize must be a positive integer.");
        }


        public async Task<(bool Success, string Message)> TestConnectionAsync(int id)
        {
            CollectorConfiguration? config = await GetByIdAsync(id);
            if (config == null)
                return (false, $"Configuration with Id {id} not found.");

            SQLServerConfigDto connectionDetails = JsonSerializer.Deserialize<SQLServerConfigDto>(config.ConnectionJson);
            if (connectionDetails == null)
                return (false, $"Configuration with Id {id} has invalid connection details.");
            try
            {
                string connectionString;
                if (connectionDetails.IsWindowsAuthentication)
                {
                    connectionString =  $"Server={connectionDetails.Server};" +
                                        $"Database={connectionDetails.DatabaseName};" +
                                        $"Integrated Security=True;" +
                                        $"TrustServerCertificate=True;";
                }
                else { 
                 connectionString = $"Server={connectionDetails.Server};Database={connectionDetails.DatabaseName};User Id={connectionDetails.UserName};Password={connectionDetails.Password};";
            }
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    return (true, "Connection successful");
                }
            }
            catch (Exception ex)
            {
                return (false, $"Connection failed: {ex.Message}");
            }
        }

        public async Task<string> SelectStatement(int id)
        {
            CollectorConfiguration? config = await GetByIdAsync(id);

            var connectionDetails = JsonSerializer.Deserialize<SQLServerConfigDto>(config.ConnectionJson);
            string connectionString;
            if (connectionDetails == null)
                return string.Empty;
            if(connectionDetails.IsWindowsAuthentication)
            {
                connectionString = $"Server={connectionDetails.Server};" +
                                   $"Database={connectionDetails.DatabaseName};" +
                                   $"Integrated Security=True;" +
                                   $"TrustServerCertificate=True;";
            }
            else
            {
                 connectionString =
                $"Server={connectionDetails.Server};Database={connectionDetails.DatabaseName};User Id={connectionDetails.UserName};Password={connectionDetails.Password};TrustServerCertificate=True;";
            }

            var columnNames = new List<string>();
            string tableName = $"{connectionDetails.TableName}";
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                await con.OpenAsync();

                string sql = @"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@TableName", tableName);

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            columnNames.Add($"{reader["COLUMN_NAME"]}");
                        }
                    }
                }
            }

            if (columnNames.Count == 0)
                return string.Empty;

            return $"SELECT {string.Join(", ", columnNames)} FROM [{tableName}]";
        }
        public async Task<List<ColumnInfo>> GetSourceColumns(int collectorId)
        {
            CollectorConfiguration? config = await GetByIdAsync(collectorId);

            var connectionDetails = JsonSerializer.Deserialize<SQLServerConfigDto>(config.ConnectionJson);
            List<ColumnInfo> columns = new();

            var connectionString = $"Server={connectionDetails.Server};Database={connectionDetails.DatabaseName};User Id={connectionDetails.UserName};Password={connectionDetails.Password};";
            using SqlConnection con = new SqlConnection(connectionString);

            await con.OpenAsync();

            string sql =
            @"SELECT COLUMN_NAME,
             DATA_TYPE,
             IS_NULLABLE
      FROM INFORMATION_SCHEMA.COLUMNS
      WHERE TABLE_NAME=@Table
      ORDER BY ORDINAL_POSITION";

            SqlCommand cmd = new(sql, con);
            string tableName = $"{config.CollectorName}_Row_{collectorId}";
            cmd.Parameters.AddWithValue("@Table", tableName);

            SqlDataReader reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columns.Add(new ColumnInfo
                {
                    ColumnName = reader["COLUMN_NAME"].ToString(),
                    DataType = reader["DATA_TYPE"].ToString(),
                    IsNullable = reader["IS_NULLABLE"].ToString() == "YES"
                });
            }

            return columns;
        }


        public async Task<List<ColumnInfo>> GetRowTableColumns(int collectorId)
        {
            CollectorConfiguration? config = await GetByIdAsync(collectorId);
            int collectorNo = getCollectorNo(collectorId);
            if (config == null)
                return new List<ColumnInfo>();

            var columns = new List<ColumnInfo>();

            await using var con = new SqlConnection(destinationConnection);
            await con.OpenAsync();

            const string sql = @"
        SELECT COLUMN_NAME,
               DATA_TYPE,
               IS_NULLABLE
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = @Schema
          AND TABLE_NAME   = @Table
        ORDER BY ORDINAL_POSITION";

            await using var cmd = new SqlCommand(sql, con);

            string tableName = $"Collector_Row_{collectorNo}";   // no brackets, no "dbo."

            cmd.Parameters.Add("@Schema", SqlDbType.NVarChar, 128).Value = "dbo";
            cmd.Parameters.Add("@Table", SqlDbType.NVarChar, 128).Value = tableName;

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columns.Add(new ColumnInfo
                {
                    ColumnName = reader["COLUMN_NAME"].ToString(),
                    DataType = reader["DATA_TYPE"].ToString(),
                    IsNullable = reader["IS_NULLABLE"].ToString() == "YES"
                });
            }

            return columns;
        }


       
        public async Task CopyDataToSqlDestination(
    int collectorId,
    string collectorName,
    string selectQuery)
        {
            int createBy = Convert.ToInt32(
               _httpContextAccessor.HttpContext?
                   .User.FindFirst("UserId")?.Value ?? "0");

            const int batchSize = 5000;
            bool createTableIfMissing = true;

            CollectorConfiguration? config = await GetByIdAsync(collectorId);
            if (config == null)
                throw new ArgumentException($"Collector configuration with Id {collectorId} was not found.");

            var connectionDetails = JsonSerializer.Deserialize<SQLServerConfigDto>(config.ConnectionJson);
            if (connectionDetails == null)
                throw new ArgumentException($"Configuration with Id {collectorId} has invalid connection details.");
            await CreateArchiveConfigAsync(collectorId, collectorName, selectQuery, connectionDetails.SourceKeyColumn, createBy, DateTime.Now);
        
            
        }
        // ---------------------------------------------------------------
        // Watermark helpers (int / bigint / decimal / datetime / guid / string)
        // ---------------------------------------------------------------
        private static (string Text, string Type) SerializeWatermark(object v) => v switch
        {
            byte or short or int or long => (Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture), "int64"),
            decimal d => (d.ToString(CultureInfo.InvariantCulture), "decimal"),
            DateTime dt => (dt.ToString("O", CultureInfo.InvariantCulture), "datetime2"),
            DateTimeOffset dto => (dto.ToString("O", CultureInfo.InvariantCulture), "datetimeoffset"),
            Guid g => (g.ToString("D"), "guid"),
            string s => (s, "string"),
            _ => throw new NotSupportedException($"Key type {v.GetType().Name} is not supported as a watermark.")
        };

        private static SqlParameter BuildWatermarkParam(string name, string text, string type) => type switch
        {
            "int64" => new SqlParameter(name, SqlDbType.BigInt) { Value = long.Parse(text, CultureInfo.InvariantCulture) },
            "decimal" => new SqlParameter(name, SqlDbType.Decimal) { Value = decimal.Parse(text, CultureInfo.InvariantCulture) },
            "datetime2" => new SqlParameter(name, SqlDbType.DateTime2) { Value = DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) },
            "datetimeoffset" => new SqlParameter(name, SqlDbType.DateTimeOffset) { Value = DateTimeOffset.Parse(text, CultureInfo.InvariantCulture) },
            "guid" => new SqlParameter(name, SqlDbType.UniqueIdentifier) { Value = Guid.Parse(text) },
            "string" => new SqlParameter(name, SqlDbType.NVarChar, 400) { Value = text },
            _ => throw new NotSupportedException($"Unknown watermark type '{type}'.")
        };

        // ---------------------------------------------------------------
        // Main method
        // ---------------------------------------------------------------
        public async Task<int> CopyDataToSqlDestination(
            int collectorId,
            string collectorName,
            string baseQuery,      // built on the server, e.g. "SELECT * FROM dbo.Alarms"
            string keyColumn)      // e.g. "AlarmId" (must be validated/whitelisted)
        {
            const int batchSize = 5000;

            CollectorConfiguration? config = await GetByIdAsync(collectorId)
                ?? throw new KeyNotFoundException($"Collector {collectorId} not found.");

            var cd = JsonSerializer.Deserialize<SQLServerConfigDto>(config.ConnectionJson)
                ?? throw new ArgumentException("Invalid connection details.");
            SqlConnectionStringBuilder csb;
            if (cd.IsWindowsAuthentication)
            {
                 csb = new SqlConnectionStringBuilder
                {
                    DataSource = cd.Server,
                    InitialCatalog = cd.DatabaseName,
                    IntegratedSecurity = true,
                    TrustServerCertificate = true
                };
            }
            else
            {
                 csb = new SqlConnectionStringBuilder
                {
                    DataSource = cd.Server,
                    InitialCatalog = cd.DatabaseName,
                    UserID = cd.UserName,
                    Password = cd.Password,
                    TrustServerCertificate = true
                };
            }
            

            string quotedKey = "[" + keyColumn.Replace("]", "]]") + "]";
            string quotedDestination = QuoteTableName($"dbo.Collector_Row_{config.CollectorNo}");
         

            await using var destConn = new SqlConnection(destinationConnection);
            await destConn.OpenAsync();
            await using var tx = (SqlTransaction)await destConn.BeginTransactionAsync();

            try
            {
                // 1) Read the last watermark (stored as text + type tag)
                string? lastText = null, lastType = null;
                await using (var cmd = new SqlCommand(
                    "SELECT LastValue, LastValueType FROM dbo.ArchiveState WITH (UPDLOCK, HOLDLOCK) WHERE CollectorId = @id",
                    destConn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", collectorId);
                    await using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync() && !r.IsDBNull(0))
                    {
                        lastText = r.GetString(0);
                        lastType = r.IsDBNull(1) ? "int64" : r.GetString(1);
                    }
                }
                bool hasWatermark = lastText != null;

                // 2) Read only NEW rows from the source
                await using var srcConn = new SqlConnection(csb.ConnectionString);
                await srcConn.OpenAsync();

                string sql = $@"
    SELECT * FROM ({baseQuery}) AS q
    {(hasWatermark ? $"WHERE q.{quotedKey} > @last" : "")}
    ORDER BY q.{quotedKey}";

                await using var srcCmd = new SqlCommand(sql, srcConn) { CommandTimeout = 0 };
                if (hasWatermark)
                    srcCmd.Parameters.Add(BuildWatermarkParam("@last", lastText!, lastType!));
                await using var reader = await srcCmd.ExecuteReaderAsync();

                // 3) Create tables if missing (inside the same transaction)
                string createSql = BuildCreateTableIfMissingSql(quotedDestination, reader.GetColumnSchema());
                await using (var c = new SqlCommand(createSql, destConn, tx))
                    await c.ExecuteNonQueryAsync();

               

                // 4) Bulk copy
                int copied = 0;
                using var bulk = new SqlBulkCopy(destConn, SqlBulkCopyOptions.Default, tx)
                {
                    DestinationTableName = quotedDestination,
                    BatchSize = batchSize,
                    BulkCopyTimeout = 0,
                    EnableStreaming = true,
                    NotifyAfter = batchSize
                };
                for (int i = 0; i < reader.FieldCount; i++)
                    bulk.ColumnMappings.Add(reader.GetName(i), reader.GetName(i));
                //bulk.SqlRowsCopied += (_, e) => copied = (int)e.RowsCopied;

                await bulk.WriteToServerAsync(reader);

                // Exact count (event only fires every NotifyAfter rows).
                // If your SqlClient version lacks RowsCopied, remove this line.
                // Exact count of rows copied in this run
                string countSql = $"SELECT COUNT_BIG(*) FROM {quotedDestination}" +
                                  (hasWatermark ? $" WHERE {quotedKey} > @last" : "");

                await using (var countCmd = new SqlCommand(countSql, destConn, tx))
                {
                    if (hasWatermark)
                        countCmd.Parameters.Add(BuildWatermarkParam("@last", lastText!, lastType!));
                    copied = (int)(long)(await countCmd.ExecuteScalarAsync())!;
                }

                // 5) Find the new max key (TOP 1 works for guid too) and save watermark
                object? newMax;
                await using (var maxCmd = new SqlCommand(
                    $"SELECT TOP (1) {quotedKey} FROM {quotedDestination} ORDER BY {quotedKey} DESC",
                    destConn, tx))
                {
                    newMax = await maxCmd.ExecuteScalarAsync();
                }

                if (newMax != null && newMax != DBNull.Value)
                {
                    var (text, type) = SerializeWatermark(newMax);

                    await using var upsert = new SqlCommand(@"
        MERGE dbo.ArchiveState AS t
        USING (SELECT @id AS CollectorId, @val AS LastValue, @type AS LastValueType) AS s
        ON t.CollectorId = s.CollectorId
        WHEN MATCHED THEN UPDATE SET LastValue = s.LastValue, LastValueType = s.LastValueType, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (CollectorId, LastValue, LastValueType) VALUES (s.CollectorId, s.LastValue, s.LastValueType);",
                        destConn, tx);
                    upsert.Parameters.AddWithValue("@id", collectorId);
                    upsert.Parameters.AddWithValue("@val", text);
                    upsert.Parameters.AddWithValue("@type", type);
                    await upsert.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return copied;
            }
            catch
            {
                await tx.RollbackAsync();   // nothing is saved, watermark unchanged, next run retries safely
                throw;
            }
        }
        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private sealed record TargetFieldInfo(string Name, string DataType);

        /// Reads active fields from [SynfoAlarmConfiguration].[dbo].[TargetField]
        private async Task<List<TargetFieldInfo>> LoadTargetFieldsAsync()
        {
            var list = new List<TargetFieldInfo>();

            // Connection string of the DB that contains the TargetField table
            await using var conn = new SqlConnection(destinationConnection);
            await conn.OpenAsync();

            const string sql = @"
        SELECT TargetFieldName, TargetFiledDataType
        FROM   dbo.TargetField
        WHERE  IsActive = 1
        ORDER BY TargetFieldId;";

            await using var cmd = new SqlCommand(sql, conn);
            await using var r = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                string name = r.GetString(0);
                string dataType = r.IsDBNull(1) ? "string" : r.GetString(1);
                list.Add(new TargetFieldInfo(name, dataType));
            }

            return list;
        }

        private static readonly string[] IndexedColumns =
    { "EventTimeStamp", "SourceName", "Active", "Acked" };

        private static string BuildCreateTargetTableIfMissingSql(
            string quotedTable, string plainName, List<TargetFieldInfo> fields)
        {
            // Safe identifier for constraint/index names
            string safeName = System.Text.RegularExpressions.Regex.Replace(plainName, @"[^A-Za-z0-9_]", "_");

            // De-duplicate, and remove EventID (it is added separately as the PK)
            var otherFields = fields
                .GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Where(f => !f.Name.Equals("EventID", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var colDefs = new List<string>
    {
        "    [EventID] BIGINT NOT NULL"
    };
            colDefs.AddRange(otherFields.Select(f =>
                $"    [{f.Name.Replace("]", "]]")}] {MapToSqlType(f.DataType)} NULL"));

            colDefs.Add($"    CONSTRAINT [PK_{safeName}] PRIMARY KEY CLUSTERED ([EventID])");

            // Non-clustered indexes, only for columns that actually exist in the table
            var indexSql = new List<string>();
            foreach (string idxCol in IndexedColumns)
            {
                var match = otherFields.FirstOrDefault(
                    f => f.Name.Equals(idxCol, StringComparison.OrdinalIgnoreCase));

                if (match != null)
                {
                    string col = match.Name.Replace("]", "]]");
                    indexSql.Add(
                        $"    CREATE NONCLUSTERED INDEX [IX_{safeName}_{idxCol}] ON {quotedTable} ([{col}]);");
                }
            }

            return
        $@"IF OBJECT_ID(N'{quotedTable.Replace("'", "''")}', N'U') IS NULL
BEGIN
    CREATE TABLE {quotedTable} (
{string.Join(",\n", colDefs)}
    );
{string.Join("\n", indexSql)}
END";
        }

        /// Maps the value stored in TargetField.TargetFiledDataType to a SQL Server type.
        /// Whitelist only, so nothing from the table can inject SQL.
        private static string MapToSqlType(string dataType)
        {
            string t = (dataType ?? "").Trim().ToLowerInvariant();

            // Already a valid SQL type like nvarchar(100), decimal(18,2), int ...
            if (System.Text.RegularExpressions.Regex.IsMatch(t,
                @"^(bigint|int|smallint|tinyint|bit|float|real|date|datetime|datetime2|uniqueidentifier|" +
                @"(n?var)?char\((\d+|max)\)|decimal\(\d+,\s*\d+\)|numeric\(\d+,\s*\d+\))$"))
                return t;

            return t switch
            {
                "string" or "text" or "varchar" or "nvarchar" => "NVARCHAR(500)",
                "int" or "int32" or "integer" => "INT",
                "long" or "int64" or "bigint" => "BIGINT",
                "short" or "int16" => "SMALLINT",
                "decimal" or "numeric" or "money" => "DECIMAL(18,4)",
                "double" or "float" => "FLOAT",
                "bool" or "boolean" or "bit" => "BIT",
                "datetime" or "timestamp" => "DATETIME2",
                "date" => "DATE",
                "guid" or "uniqueidentifier" => "UNIQUEIDENTIFIER",
                _ => "NVARCHAR(500)"   // safe default
            };
        }
        // ---------- Helpers ----------

        // Safely quotes "schema.table" -> [schema].[table] (prevents SQL injection via table name)
        private static string QuoteTableName(string name)
        {
            var parts = name.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length is < 1 or > 2)
                throw new ArgumentException("Destination table must be 'table' or 'schema.table'.");

            if (parts.Length == 1)
                parts = new[] { "dbo", parts[0] };

            return string.Join(".", parts.Select(p => $"[{p.Replace("]", "]]")}]"));
        }

        private static string BuildCreateTableIfMissingSql(
            string quotedTable,
            IReadOnlyCollection<DbColumn> columns)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"IF OBJECT_ID(N'{quotedTable.Replace("'", "''")}', N'U') IS NULL");
            sb.AppendLine($"CREATE TABLE {quotedTable} (");

            sb.AppendLine(string.Join(",\n", columns.Select(c =>
            {
                string colName = $"[{c.ColumnName.Replace("]", "]]")}]";
                string nullable = (c.AllowDBNull ?? true) ? "NULL" : "NOT NULL";
                return $"    {colName} {GetSqlType(c)} {nullable}";
            })));

            sb.AppendLine(");");
            return sb.ToString();
        }

        private static string GetSqlType(DbColumn c)
        {
            string type = (c.DataTypeName ?? "nvarchar").ToLowerInvariant();
            int size = c.ColumnSize ?? 0;

            switch (type)
            {
                case "char":
                case "varchar":
                case "nchar":
                case "nvarchar":
                case "binary":
                case "varbinary":
                    string len = (size <= 0 || size == int.MaxValue || size > 8000 ||
                                 (type.StartsWith("n") && size > 4000))
                        ? "MAX"
                        : size.ToString();
                    return $"{type}({len})";

                case "decimal":
                case "numeric":
                    return $"{type}({c.NumericPrecision ?? 18},{c.NumericScale ?? 0})";

                case "datetime2":
                case "datetimeoffset":
                case "time":
                    return $"{type}({c.NumericScale ?? 7})";

                case "sql_variant":
                    return "sql_variant";

                default:
                    // int, bigint, bit, date, datetime, float, real, uniqueidentifier, money, xml, etc.
                    return type;
            }

        }


        public async Task<int> CreateArchiveConfigAsync(int collectorId,
    string collectorName,
    string TableQuery, string KeyColumn, int CreateBy,DateTime CreateDate)
        {
            // Validation
            if (collectorId <= 0)
                throw new ArgumentException("CollectorId is required.");

            if (string.IsNullOrWhiteSpace(TableQuery) ||
                !TableQuery.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("TableQuery must be a SELECT statement.");

            if (TableQuery.Contains(';'))
                throw new ArgumentException("TableQuery must not contain ';'.");

            if (!Regex.IsMatch(KeyColumn ?? "", @"^[A-Za-z_][A-Za-z0-9_]*$"))
                throw new ArgumentException("KeyColumn must be a plain column name.");

            const string sql = @"
        INSERT INTO dbo.ArchiveConfig (CollectorId, TableQuery, KeyColumn,CreateDate, CreateBy)
        OUTPUT INSERTED.Id
        VALUES (@CollectorId, @TableQuery, @KeyColumn,@CreateDate, @CreateBy);";

            await using var conn = new SqlConnection(destinationConnection);
            return await conn.ExecuteScalarAsync<int>(sql, new
            {
                collectorId,
                TableQuery,
                KeyColumn,
                CreateDate,
                CreateBy

            });
        }




        // Get all, optionally only active ones
        public async Task<IEnumerable<ArchiveConfigDto>> GetArchiveConfigsAsync(bool? isActive = null)
        {
            const string sql = @"
        SELECT Id, CollectorId, TableQuery, KeyColumn, IsActive,
               CreateDate, UpdateDate, CreateBy, UpdateBy
        FROM dbo.ArchiveConfig
        WHERE (@IsActive IS NULL OR IsActive = @IsActive)
        ORDER BY Id DESC;";

            await using var conn = new SqlConnection(destinationConnection);
            return await conn.QueryAsync<ArchiveConfigDto>(sql, new { IsActive = isActive });
        }

        // Get one by Id
        public async Task<ArchiveConfigDto?> GetArchiveConfigByIdAsync(int id)
        {
            const string sql = @"
        SELECT Id, CollectorId, TableQuery, KeyColumn, IsActive,
               CreateDate, UpdateDate, CreateBy, UpdateBy
        FROM dbo.ArchiveConfig
        WHERE Id = @Id;";

            await using var conn = new SqlConnection(destinationConnection);
            return await conn.QueryFirstOrDefaultAsync<ArchiveConfigDto>(sql, new { Id = id });
        }

        public int getCollectorNo(int collectorId)
        {
            string sql = @"SELECT CollectorNo FROM CollectorConfiguration WHERE CollectorId= @CollectorId";
             using var conn = new SqlConnection(destinationConnection);
            return  conn.QueryFirstOrDefault<int>(sql, new { CollectorId = collectorId });

        }
        // Get one by CollectorId
        public async Task<ArchiveConfigDto?> GetArchiveConfigByCollectorIdAsync(int collectorId)
        {
            const string sql = @"
        SELECT Id, CollectorId, TableQuery, KeyColumn, IsActive,
               CreateDate, UpdateDate, CreateBy, UpdateBy
        FROM dbo.ArchiveConfig
        WHERE CollectorId = @CollectorId;";

            await using var conn = new SqlConnection(destinationConnection);
            return await conn.QueryFirstOrDefaultAsync<ArchiveConfigDto>(sql, new { CollectorId = collectorId });
        }




        public async Task<List<int>> GetUnmatchedCollectorsAsync(
      )
        {
            List<int> inputList = new List<int>
            {
                1, 2, 3, 4, 5, 6, 7, 8, 9
            };
            List<int> dbList = new List<int>();

            using (SqlConnection con = new SqlConnection(destinationConnection))
            {
                await con.OpenAsync();

                string query = @"
                SELECT TOP (10) CollectorNo
                FROM dbo.CollectorConfiguration";

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            dbList.Add(Convert.ToInt32(reader[0]));
                        }
                    }
                }
            }

            // Return values missing from database
            return inputList.Except(dbList).ToList();
        }
    }
}