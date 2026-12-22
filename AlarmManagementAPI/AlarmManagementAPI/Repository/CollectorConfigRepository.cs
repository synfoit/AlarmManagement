namespace AlarmManagementAPI.Repository;
using Npgsql;
using NpgsqlTypes;
using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Models;
using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;


public class CollectorConfigurationRepository : ICollectorConfigurationRepository
{
    private readonly string _connectionString;
    private readonly string _destinationConnection;
    public CollectorConfigurationRepository(string connectionString,string destinationSting)
    {
        _connectionString = connectionString;
        _destinationConnection = destinationSting;
       
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<int> CreateAsync(CollectorConfiguration config)
    {
        const string sql = @"
INSERT INTO dbo.CollectorConfiguration
    (CollectorName, CollectorNo, SourceType, ConnectionJson, PollIntervalSeconds, BatchSize, IsActive, CreatedDateTime, CreatedBy)
OUTPUT INSERTED.CollectorId
VALUES
    (@CollectorName, @CollectorNo, @SourceType, @ConnectionJson, @PollIntervalSeconds, @BatchSize, @IsActive, @CreatedDateTime, @CreatedBy);";

        using var conn = CreateConnection();




        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            config.CollectorName,
            config.CollectorNo,
            SourceType = config.SourceType.ToString(),
            config.ConnectionJson,
            config.PollIntervalSeconds,
            config.BatchSize,
            config.IsActive,
            config.CreatedDateTime,
            config.CreatedBy
        });
    }

    public async Task<CollectorConfiguration?> GetByIdAsync(int collectorId)
    {
        const string sql = "SELECT * FROM dbo.CollectorConfiguration WHERE CollectorId = @CollectorId;";
        using var conn = CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync(sql, new { CollectorId = collectorId });
        return row is null ? null : MapToConfig(row);
    }

    public async Task<bool> IsCollectorNoExistsAsync(int collectorNo)
    {
        const string sql = @"
        SELECT CASE 
            WHEN EXISTS (
                SELECT 1
                FROM dbo.CollectorConfiguration
                WHERE CollectorNo = @CollectorNo
            )
            THEN 1
            ELSE 0
        END;";

        using var conn = CreateConnection();

        return await conn.ExecuteScalarAsync<bool>(
            sql,
            new { CollectorNo = collectorNo });
    }


    public async Task<IEnumerable<CollectorConfiguration>> GetAllAsync(bool includeInactive = false)
    {
        var sql = includeInactive
            ? "SELECT * FROM dbo.CollectorConfiguration ORDER BY CollectorId;"
            : "SELECT * FROM dbo.CollectorConfiguration WHERE IsActive = 1 ORDER BY CollectorId;";

        using var conn = CreateConnection();
        var rows = await conn.QueryAsync(sql);
        return rows.Select(MapToConfig);
    }
    public async Task<IEnumerable<CollectorConfigurationData>> GetAllDataAsync(
     bool includeInactive = false)
    {
        const string sql = """
        SELECT 
            CollectorId,
            CollectorName,
            CollectorNo
        FROM dbo.CollectorConfiguration
        WHERE (@IncludeInactive = 1 OR IsActive = 1)
        ORDER BY CollectorId;
        """;

        using var conn = CreateConnection();

        return await conn.QueryAsync<CollectorConfigurationData>(
            sql,
            new { IncludeInactive = includeInactive });
    }
    public async Task<bool> UpdateAsync(CollectorConfiguration config)
    {
        const string sql = @"
UPDATE dbo.CollectorConfiguration
SET CollectorName        = @CollectorName,
    CollectorNo              = @CollectorNo,
    SourceType             = @SourceType,
    ConnectionJson          = @ConnectionJson,
    PollIntervalSeconds      = @PollIntervalSeconds,
    BatchSize                 = @BatchSize,
    IsActive                    = @IsActive,
    UpdatedDateTime                  = @UpdatedDateTime,
    UpdatedBy   = @UpdatedBy
WHERE CollectorId = @CollectorId;";

        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(sql, new
        {
            config.CollectorId,
            config.CollectorName,
            config.CollectorNo,
            SourceType = config.SourceType.ToString(),
            config.ConnectionJson,
            config.PollIntervalSeconds,
            config.BatchSize,
            config.IsActive,
            config.UpdatedDateTime,
            config.UpdatedBy
        });
        return rows > 0;
    }

    public async Task<bool> DeactivateAsync(int collectorId, DateTime updatedDateTime, int updatedBy)
    {
        const string sql = @"
UPDATE dbo.CollectorConfiguration
SET IsActive = 0, UpdatedDateTime = @UpdatedDateTime, UpdatedBy = @UpdatedBy
WHERE CollectorId = @CollectorId;";

        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(sql, new { CollectorId = collectorId, UpdatedDateTime = updatedDateTime, UpdatedBy = updatedBy });
        return rows > 0;
    }

    public async Task<bool> HardDeleteAsync(int collectorId)
    {
        const string sql = "DELETE FROM dbo.CollectorConfiguration WHERE CollectorId = @CollectorId;";
        using var conn = CreateConnection();
        try
        {
            var rows = await conn.ExecuteAsync(sql, new { CollectorId = collectorId });
            return rows > 0;
        }
        catch (SqlException ex) when (ex.Number == 547) // FK constraint violation
        {
            throw new InvalidOperationException(
                $"Cannot permanently delete CollectorId {collectorId}: it has dependent field " +
                "mappings, watermark, or health log rows. Remove those first, or use " +
                "DeactivateAsync for a soft delete instead.", ex);
        }
    }


    public async Task EnsurePostgresDatabaseExists(
    string postgresConnectionString)
    {
        var builder =
            new NpgsqlConnectionStringBuilder(postgresConnectionString);

        string databaseName = builder.Database;

        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException(
                "PostgreSQL database name is required.");

        // Connect to the default PostgreSQL database
        builder.Database = "postgres";

        await using var connection =
            new NpgsqlConnection(builder.ConnectionString);

        await connection.OpenAsync();

        const string checkDatabaseQuery = @"
        SELECT 1
        FROM pg_database
        WHERE datname = @databaseName;
    ";

        await using (var checkCommand =
            new NpgsqlCommand(checkDatabaseQuery, connection))
        {
            checkCommand.Parameters.AddWithValue(
                "@databaseName",
                databaseName);

            var result =
                await checkCommand.ExecuteScalarAsync();

            if (result != null)
                return;
        }

        // Database does not exist, create it.
        // PostgreSQL identifiers cannot be parameters,
        // so quote the database name safely.
        string safeDatabaseName =
            "\"" + databaseName.Replace("\"", "\"\"") + "\"";

        string createDatabaseQuery =
            $"CREATE DATABASE {safeDatabaseName};";

        await using var createCommand =
            new NpgsqlCommand(createDatabaseQuery, connection);

        await createCommand.ExecuteNonQueryAsync();
    }

    private static CollectorConfiguration MapToConfig(dynamic row)
    {
        return new CollectorConfiguration
        {
            CollectorId = row.CollectorId,
            CollectorNo =row.CollectorNo,
            CollectorName = row.CollectorName,
            SourceType = Enum.Parse<SourceType>((string)row.SourceType),
            ConnectionJson = row.ConnectionJson,
            PollIntervalSeconds = row.PollIntervalSeconds,
            BatchSize = row.BatchSize,
            IsActive = row.IsActive,
            CreatedDateTime = row.CreatedDateTime,
            UpdatedDateTime = row.UpdatedDateTime
        };
    }




    

}
