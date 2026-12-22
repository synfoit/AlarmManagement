namespace AlarmManagementAPI.Services.ETL;

using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using Dapper;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Presentation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

public sealed class EtlExecutionService
{
    private readonly ApplicationDbContext _db;
    private readonly string _connectionString;
    private readonly ILogger<EtlExecutionService> _logger;

    private const int BatchSize = 5000;

    private const string SourceDatabase = "SynfoAlarmConfiguration";
    private const string TargetDatabase = "SynfoAlarmConfiguration";
    private const string TargetSchema = "dbo";
    private readonly TransformationRuleEngine _engine;
    public EtlExecutionService(
        ApplicationDbContext db,
        IConfiguration configuration,
        ILogger<EtlExecutionService> logger,
        TransformationRuleEngine engine)
    {
        _db = db;
        _logger = logger;

        _connectionString =
            configuration.GetConnectionString("SynfoAlarmConfiguration")
            ?? throw new InvalidOperationException(
                "Connection string SynfoAlarmConfiguration not found.");
        _engine = engine;
    }

    public async Task<Guid> ExecuteAsync(
        int configurationId,
        CancellationToken ct = default)
    {
        // 1. Load ETL configuration.
        var config = await _db.EtlConfiguration
            .SingleOrDefaultAsync(
                x => x.Id == configurationId && x.IsActive,
                ct);
        int CollectoreId = config.CollectorId;
        if (config == null)
            throw new InvalidOperationException(
                "ETL configuration not found or inactive.");

        var mappings =
            JsonSerializer.Deserialize<List<MappingDto>>(
                config.MappingsJson) ?? new();

        ValidateConfiguration(config, mappings);

        // 2. Create execution history.
        var execution = new EtlJobExecution
        {
            Id = Guid.NewGuid(),
            ConfigurationId = config.Id,
            ConfigurationVersion = config.CurrentVersion,
            Status = "Running",
            StartedAtUtc = DateTime.Now
        };

        _db.EtlJobExecution.Add(execution);
        await _db.SaveChangesAsync(ct);

        try
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync(ct);

            await using var transaction =
                (SqlTransaction)await connection.BeginTransactionAsync(ct);

            try
            {
                // 3. Read source data.
                var sourceData = await ReadSourceDataAsync(
                    connection,
                    transaction,
                    config,
                    mappings,
                    ct);

                execution.RowsRead = sourceData.Rows.Count;

                // 4. Transform source data.
                var targetData = TransformData(
                    sourceData,
                    mappings);



                //// 5. Create target table if it does not exist.
                //await EnsureTargetTableExistsAsync(
                //    connection,
                //    transaction,
                //    TargetDatabase,
                //    TargetSchema,
                //    config.TargetTable,
                //    mappings,
                //    ct);

                // 6. Insert transformed records.
                if (targetData.Rows.Count > 0)
                {
                    await BulkInsertAsync(
                        connection,
                        transaction,
                        TargetDatabase,
                        TargetSchema,
                        config.TargetTable,
                        targetData,
                        ct);
                }

                execution.RowsInserted = targetData.Rows.Count;
                execution.RowsSkipped = 0;
                execution.RowsFailed = 0;

                // 7. Update watermark.
                if (config.IncrementalLoad &&
                    sourceData.Rows.Count > 0)
                {
                    var lastRow =
                        sourceData.Rows[sourceData.Rows.Count - 1];

                    config.LastWatermarkValue =
                        Convert.ToString(
                            lastRow[config.WatermarkColumn!],
                            CultureInfo.InvariantCulture);
                }

                // 8. Commit target transaction.
                await transaction.CommitAsync(ct);

                // 9. Save completed execution and watermark.
                execution.Status = "Completed";
                execution.CompletedAtUtc = DateTime.Now;

                await _db.SaveChangesAsync(ct);

                return execution.Id;
            }
            catch
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);

                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "ETL execution failed. ConfigurationId: {Id}",
                configurationId);

            // Reload tracking state before saving failure history.
            _db.ChangeTracker.Clear();

            var failedExecution = await _db.EtlJobExecution
                .SingleOrDefaultAsync(
                    x => x.Id == execution.Id,
                    CancellationToken.None);

            if (failedExecution != null)
            {
                failedExecution.Status = "Failed";
                failedExecution.ErrorMessage = ex.Message;
                failedExecution.CompletedAtUtc = DateTime.Now;

                await _db.SaveChangesAsync(
                    CancellationToken.None);
            }

            throw;
        }
    }

    // ---------------------------------------------------------
    // VALIDATION
    // ---------------------------------------------------------

    private static void ValidateConfiguration(
        EtlConfiguration config,
        List<MappingDto> mappings)
    {
        ValidateIdentifier(config.SourceSchema);
        ValidateIdentifier(config.SourceTable);
        ValidateIdentifier(config.TargetTable);

        if (mappings.Count == 0)
            throw new InvalidOperationException(
                "No column mappings configured.");

        foreach (var mapping in mappings)
        {
            ValidateIdentifier(mapping.SourceColumn);
            ValidateIdentifier(mapping.TargetColumn);
        }

        if (mappings.GroupBy(
                x => x.TargetColumn,
                StringComparer.OrdinalIgnoreCase)
            .Any(g => g.Count() > 1))
        {
            throw new InvalidOperationException(
                "Duplicate target columns found.");
        }

        if (config.IncrementalLoad)
        {
            if (string.IsNullOrWhiteSpace(config.WatermarkColumn))
                throw new InvalidOperationException(
                    "Watermark column is required.");

            ValidateIdentifier(config.WatermarkColumn);

            if (!mappings.Any(x =>
                x.SourceColumn.Equals(
                    config.WatermarkColumn,
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "Add the watermark column to your source mappings.");
            }
        }
    }

    private static string ValidateIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Regex.IsMatch(
                value,
                @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new InvalidOperationException(
                $"Invalid SQL identifier: {value}");
        }

        return $"[{value}]";
    }

    // ---------------------------------------------------------
    // READ SOURCE DATA
    // ---------------------------------------------------------

    private static async Task<DataTable> ReadSourceDataAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        EtlConfiguration config,
        List<MappingDto> mappings,
        CancellationToken ct)
    {
        var columns = mappings
            .Select(x => x.SourceColumn)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var whereClause = "";

        if (config.IncrementalLoad &&
            !string.IsNullOrWhiteSpace(config.LastWatermarkValue))
        {
            whereClause =
                $"WHERE [{config.WatermarkColumn}] > @LastWatermark";
        }

        var orderClause = config.IncrementalLoad
            ? $"ORDER BY [{config.WatermarkColumn}] ASC"
            : "";

        var sql = $@"
            SELECT TOP (@BatchSize)
                {string.Join(", ", columns.Select(x => $"[{x}]"))}
            FROM [{SourceDatabase}].[{config.SourceSchema}].[{config.SourceTable}]
            {whereClause}
            {orderClause};";

        await using var command =
            new SqlCommand(sql, connection, transaction);

        command.Parameters.Add(
            "@BatchSize", SqlDbType.Int).Value = BatchSize;

        if (config.IncrementalLoad &&
            !string.IsNullOrWhiteSpace(config.LastWatermarkValue))
        {
            command.Parameters.Add(
                "@LastWatermark",
                SqlDbType.NVarChar,
                200).Value = config.LastWatermarkValue;
        }

        var data = new DataTable();

        await using var reader =
            await command.ExecuteReaderAsync(ct);

        data.Load(reader);

        return data;
    }

    private DataTable TransformData(
        DataTable source,
        List<MappingDto> mappings)
    {
        var target = new DataTable();

        foreach (var mapping in mappings)
        {
            target.Columns.Add(
                mapping.TargetColumn,
                typeof(object));
        }

        foreach (DataRow sourceRow in source.Rows)
        {
            var targetRow = target.NewRow();
            var skipRow = false;
            foreach (var mapping in mappings)
            {
                object? value = sourceRow[mapping.SourceColumn];

                // Apply configured transformation
                value = _engine.Apply(value, mapping.Rules);
                if (ReferenceEquals(value, TransformationRuleEngine.SkipRow))
                {
                    skipRow = true;
                    break; // stop processing this row's remaining columns
                }
                targetRow[mapping.TargetColumn] =
                    value ?? DBNull.Value;
            }

            target.Rows.Add(targetRow);
        }

        return target;
    }

    

    // ---------------------------------------------------------
    // BULK INSERT
    // ---------------------------------------------------------

    private static async Task BulkInsertAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string targetDatabase,
        string targetSchema,
        string targetTable,
        DataTable data,
        CancellationToken ct)
    {
        ValidateIdentifier(targetDatabase);
        ValidateIdentifier(targetSchema);
        ValidateIdentifier(targetTable);

        using var bulkCopy = new SqlBulkCopy(
            connection,
            SqlBulkCopyOptions.CheckConstraints,
            transaction)
        {
            DestinationTableName =
                $"[{targetDatabase}].[{targetSchema}].[{targetTable}]",

            BatchSize = BatchSize,
            BulkCopyTimeout = 120
        };

        foreach (DataColumn column in data.Columns)
        {
            bulkCopy.ColumnMappings.Add(
                column.ColumnName,
                column.ColumnName);
        }

        await bulkCopy.WriteToServerAsync(data, ct);
    }


    public async Task<List<int>> GetEtlConfigurationIdsAsync(bool? isActive = null, int? collectorId = null)
    {
        const string sql = @"
        SELECT Id
        FROM dbo.EtlConfiguration
        WHERE (@IsActive IS NULL OR IsActive = @IsActive)
          AND (@CollectorId IS NULL OR CollectorId = @CollectorId)
        ORDER BY Id;";

        await using var conn = new SqlConnection(_connectionString);
        var ids = await conn.QueryAsync<int>(sql, new { IsActive = isActive, CollectorId = collectorId });
        return ids.ToList();
    }
}
