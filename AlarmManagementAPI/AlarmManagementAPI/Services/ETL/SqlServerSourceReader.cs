
using global::AlarmManagementAPI.Dtos;
using global::AlarmManagementAPI.Services.ETL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text.RegularExpressions;

namespace AlarmManagementAPI.Services.ETL;

public sealed class SqlServerSourceReader : ISourceReader
{
    private readonly IConfiguration _configuration;
    string _connectionString;

    public SqlServerSourceReader(IConfiguration configuration)
    {
        _configuration = configuration;
        _connectionString = _configuration.GetConnectionString("SynfoAlarmConfiguration") ?? throw new InvalidOperationException(
            "Connection string 'SqlServerSource' is not configured.");
    }

    //private string GetConnectionString(int collectorId)
    //{
    //    // Connection names must come from server-side configuration.
    //    var connectionString =
    //        _configuration.GetConnectionString(connectionName);

    //    if (string.IsNullOrWhiteSpace(connectionString))
    //        throw new InvalidOperationException(
    //            $"Unknown source connection: {connectionName}");

    //    return connectionString;
    //}

    private static string ValidateIdentifier(string value)
    {
        if (!Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_]*$"))
            throw new ArgumentException("Invalid SQL identifier.");

        return $"[{value}]";
    }

    public async Task<IReadOnlyList<SourceColumnDto>> GetSchemaAsync(
        int collectorId,
        //string schema,
        string table,
        CancellationToken cancellationToken = default)
    {
        var columns = new List<SourceColumnDto>();

        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = @Schema
              AND TABLE_NAME = @Table
            ORDER BY ORDINAL_POSITION;
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Schema", SqlDbType.NVarChar, 128).Value = "dbo";
        command.Parameters.Add("@Table", SqlDbType.NVarChar, 128).Value = table;

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            columns.Add(new SourceColumnDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2) == "YES"));
        }

        if (columns.Count == 0)
            throw new InvalidOperationException(
                "Source table was not found or has no visible columns.");

        return columns;
    }

    public async Task<List<Dictionary<string, object?>>> ReadAsync(
        int collectorId,
        //string schema,
        string table,
        int limit,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(limit));

        var sql = $"""
            SELECT TOP ({limit}) *
            FROM {ValidateIdentifier("dbo")}.{ValidateIdentifier(table)};
            """;

        var rows = new List<Dictionary<string, object?>>();

        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] =
                    await reader.IsDBNullAsync(i, cancellationToken)
                        ? null
                        : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }
}
