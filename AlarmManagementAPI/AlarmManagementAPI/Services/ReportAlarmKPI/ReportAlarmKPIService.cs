using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Models;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using AlarmManagementAPI.Helpers;
using static AlarmManagementAPI.Models.AlarmRateReport;
using SqlConnection = Microsoft.Data.SqlClient.SqlConnection;
using SqlCommand = Microsoft.Data.SqlClient.SqlCommand;
using SqlParameter = Microsoft.Data.SqlClient.SqlParameter;
using SqlDataReader = Microsoft.Data.SqlClient.SqlDataReader;
using AlarmManagementAPI.Services.Collector;
namespace AlarmManagementAPI.Services.ReportAlarmKPI
{
    public class ReportAlarmKPIService : IReportAlarmKPIService
    {
        private readonly IDbConnection _connection;
        private readonly IConfiguration _configuration;
        public string connectionString;
        ApplicationDbContext _ApplicationDbContext;
        readonly ICollectorConfigurationService _configurationService;
        public ReportAlarmKPIService(ICollectorConfigurationService configurationService, IDbConnection connection, IConfiguration configuration, ApplicationDbContext ApplicationDbContext)
        {
            _connection = connection;
            _configuration = configuration;
            _ApplicationDbContext = ApplicationDbContext;
            connectionString = _configuration.GetConnectionString("AlarmDatabase");
            _configurationService = configurationService;
        }
       


        public async Task<List<PlantHierarchyDto>> GetPlantAreaConsoleAsync()
        {
            var data = await (
                from p in _ApplicationDbContext.PlantMaster

                join a in _ApplicationDbContext.AreaMaster
                    on p.PlantId equals a.PlantId
                    into areaGroup

                from a in areaGroup
                    .Where(x => x.IsActive)
                    .DefaultIfEmpty()

                join c in _ApplicationDbContext.ConsoleMaster
                    on a.AreaId equals c.AreaId
                    into consoleGroup

                from c in consoleGroup
                    .Where(x => x.IsActive)
                    .DefaultIfEmpty()

                where p.IsActive

                select new
                {
                    PlantId = p.PlantId,
                    PlantName = p.PlantName,

                    AreaId = a != null ? a.AreaId : (int?)null,
                    AreaName = a != null ? a.AreaName : null,

                    ConsoleId = c != null ? c.ConsoleId : (int?)null,
                    ConsoleName = c != null ? c.ConsoleName : null
                }
            ).ToListAsync();

            var result = data
                .GroupBy(x => new
                {
                    x.PlantId,
                    x.PlantName
                })
                .Select(plant => new PlantHierarchyDto
                {
                    PlantName = plant.Key.PlantName,

                    Areas = plant
                        .Where(x => x.AreaId != null)
                        .GroupBy(x => new
                        {
                            x.AreaId,
                            x.AreaName
                        })
                        .Select(area => new AreaHierarchyDto
                        {
                            AreaName = area.Key.AreaName,

                            Consoles = area
                                .Where(x => x.ConsoleId != null)
                                .Select(x => x.ConsoleName)
                                .Distinct()
                                .ToList()
                        })
                        .ToList()
                })
                .ToList();

            return result;
        }
        public async Task<BadActorReportResult> GetTopBadActorsAsync(AlarmReportRequest request, CancellationToken ct = default)
        {
            // SP expects DATE only (no time component) — TopN is fixed at 10
            // inside the SP, so it is not passed as a parameter.
            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";

            var rows = (await _connection.QueryAsync<BadActorRow>(
                "dbo.sp_TopBadActors",
                new
                {
                    StartDate = request.StartDate.Date,
                    EndDate = request.EndDate?.Date,
                    TableName = tableName
                },
                commandType: CommandType.StoredProcedure,
                commandTimeout: 1200
            )).ToList();

            return new BadActorReportResult
            {
                StartDate = request.StartDate.Date,
                EndDate = request.EndDate?.Date,
                TotalAlarms = rows.FirstOrDefault()?.TotalAlarms ?? 0,
                Top10ContributionPercent = rows.FirstOrDefault()?.Top10ContributionPercent ?? 0,
                Rows = rows
            };
        }

        public async Task<AlarmRateReportResponse> GetAlarmRatePerHourAsync(AlarmReportRequest request, CancellationToken ct = default)
        {
            var response = new AlarmRateReportResponse();
            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            await using var connection = new SqlConnection(connectionString);
            await using var command = new SqlCommand("dbo.usp_GetAlarmRatePerHour", connection)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 1200
            };

            command.Parameters.Add("@PlantId", SqlDbType.Int).Value = (object?)request.PlantId ?? DBNull.Value;
            command.Parameters.Add("@AreaId", SqlDbType.Int).Value = (object?)request.AreaId ?? DBNull.Value;
            command.Parameters.Add("@ConsoleId", SqlDbType.Int).Value = (object?)request.ConsoleId ?? DBNull.Value;
            command.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = request.StartDate;

            command.Parameters.Add("@EndDate", SqlDbType.DateTime).Value =
                request.EndDate.HasValue
                    ? request.EndDate.Value.Date.AddDays(1).AddTicks(-1)
                    : DBNull.Value;
            command.Parameters.Add("@TableName", SqlDbType.NVarChar, 100).Value = (object?)tableName ?? DBNull.Value;
            await connection.OpenAsync(ct);
            await using var reader = await command.ExecuteReaderAsync(ct);

            // Result set 1: Console-wise
            while (await reader.ReadAsync(ct))
            {
                response.ConsoleWise.Add(new ConsoleWiseAlarmRate
                {
                    PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                    PlantName = reader.GetString(reader.GetOrdinal("PlantName")),
                    AreaId = reader.GetInt32(reader.GetOrdinal("AreaId")),
                    AreaName = reader.GetString(reader.GetOrdinal("AreaName")),
                    ConsoleId = reader.GetInt32(reader.GetOrdinal("ConsoleId")),
                    ConsoleName = reader.GetString(reader.GetOrdinal("ConsoleName")),
                    HourNo = reader.GetInt32(reader.GetOrdinal("HourNo")),
                    HourRange = reader.GetString(reader.GetOrdinal("HourRange")),
                    AlarmCount = reader.GetInt32(reader.GetOrdinal("AlarmCount")),
                    AlarmRatePerHour = reader.GetDecimal(reader.GetOrdinal("AlarmRatePerHour"))
                });
            }

            // Result set 2: Area-wise
            await reader.NextResultAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                response.AreaWise.Add(new AreaWiseAlarmRate
                {
                    PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                    PlantName = reader.GetString(reader.GetOrdinal("PlantName")),
                    AreaId = reader.GetInt32(reader.GetOrdinal("AreaId")),
                    AreaName = reader.GetString(reader.GetOrdinal("AreaName")),
                    HourNo = reader.GetInt32(reader.GetOrdinal("HourNo")),
                    HourRange = reader.GetString(reader.GetOrdinal("HourRange")),
                    AlarmCount = reader.GetInt32(reader.GetOrdinal("AlarmCount")),
                    AlarmRatePerHour = reader.GetDecimal(reader.GetOrdinal("AlarmRatePerHour"))
                });
            }

            // Result set 3: Plant-wise
            await reader.NextResultAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                response.PlantWise.Add(new PlantWiseAlarmRate
                {
                    PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                    PlantName = reader.GetString(reader.GetOrdinal("PlantName")),
                    HourNo = reader.GetInt32(reader.GetOrdinal("HourNo")),
                    HourRange = reader.GetString(reader.GetOrdinal("HourRange")),
                    AlarmCount = reader.GetInt32(reader.GetOrdinal("AlarmCount")),
                    AlarmRatePerHour = reader.GetDecimal(reader.GetOrdinal("AlarmRatePerHour"))
                });
            }

            // Result set 4: Overall (unfiltered) alarm rate
            await reader.NextResultAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                response.Overall.Add(new OverallAlarmRate
                {
                    HourNo = reader.GetInt32(reader.GetOrdinal("HourNo")),
                    HourRange = reader.GetString(reader.GetOrdinal("HourRange")),
                    AlarmCount = reader.GetInt32(reader.GetOrdinal("AlarmCount")),
                    AlarmRatePerHour = reader.GetDecimal(reader.GetOrdinal("AlarmRatePerHour"))
                });
            }

            return response;
        }





        public async Task<ChatteringAlarmReport> GetChatteringAlarmReportAsync(AlarmReportRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (request.StartDate == default)
                throw new ArgumentException("StartDate is required.");

            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            var report = new ChatteringAlarmReport();

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("dbo.usp_GetChatteringAlarmReport", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = 1800; // chattering self-join can be heavier than the rate report

                command.Parameters.Add("@PlantId", SqlDbType.Int).Value = (object)request.PlantId ?? DBNull.Value;
                command.Parameters.Add("@AreaId", SqlDbType.Int).Value = (object)request.AreaId ?? DBNull.Value;
                command.Parameters.Add("@ConsoleId", SqlDbType.Int).Value = (object)request.ConsoleId ?? DBNull.Value;
                command.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = request.StartDate;
                command.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = (object)request.EndDate ?? DBNull.Value;
                command.Parameters.Add("@TableName", SqlDbType.NVarChar, 100).Value = (object?)tableName ?? DBNull.Value;

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    // ---- Result set 1: Console-wise ----
                    while (await reader.ReadAsync())
                    {
                        report.ConsoleWise.Add(new ConsoleChatteringSummary
                        {
                            PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                            PlantName = reader["PlantName"] as string,
                            AreaId = reader.GetInt32(reader.GetOrdinal("AreaId")),
                            AreaName = reader["AreaName"] as string,
                            ConsoleId = reader.GetInt32(reader.GetOrdinal("ConsoleId")),
                            ConsoleName = reader["ConsoleName"] as string,
                            ChatteringCount = reader.GetInt32(reader.GetOrdinal("ChatteringCount")),
                            ChatteringAlarmCount = reader.GetInt32(reader.GetOrdinal("ChatteringAlarmCount")),
                            FirstChatteringTime = reader.GetDateTime(reader.GetOrdinal("FirstChatteringTime")),
                            LastChatteringTime = reader.GetDateTime(reader.GetOrdinal("LastChatteringTime"))
                        });
                    }

                    // ---- Result set 2: Area-wise ----
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            report.AreaWise.Add(new AreaChatteringSummary
                            {
                                PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                                PlantName = reader["PlantName"] as string,
                                AreaId = reader.GetInt32(reader.GetOrdinal("AreaId")),
                                AreaName = reader["AreaName"] as string,
                                ChatteringCount = reader.GetInt32(reader.GetOrdinal("ChatteringCount")),
                                ChatteringAlarmCount = reader.GetInt32(reader.GetOrdinal("ChatteringAlarmCount")),
                                FirstChatteringTime = reader.GetDateTime(reader.GetOrdinal("FirstChatteringTime")),
                                LastChatteringTime = reader.GetDateTime(reader.GetOrdinal("LastChatteringTime"))
                            });
                        }
                    }

                    // ---- Result set 3: Plant-wise ----
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            report.PlantWise.Add(new PlantChatteringSummary
                            {
                                PlantId = reader.GetInt32(reader.GetOrdinal("PlantId")),
                                PlantName = reader["PlantName"] as string,
                                ChatteringCount = reader.GetInt32(reader.GetOrdinal("ChatteringCount")),
                                ChatteringAlarmCount = reader.GetInt32(reader.GetOrdinal("ChatteringAlarmCount")),
                                FirstChatteringTime = reader.GetDateTime(reader.GetOrdinal("FirstChatteringTime")),
                                LastChatteringTime = reader.GetDateTime(reader.GetOrdinal("LastChatteringTime"))
                            });
                        }
                    }

                    // ---- Result set 4: All chattering alarms, unfiltered (raw AllEvent basis) ----
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            report.AllChatteringAlarms.Add(new RawChatteringAlarm
                            {
                                SourceName = reader["SourceName"] as string,
                                ConditionName = reader["ConditionName"] as string,
                                ChatterStartTime = reader.GetDateTime(reader.GetOrdinal("ChatterStartTime")),
                                ChatterEndTime = reader.GetDateTime(reader.GetOrdinal("ChatterEndTime")),
                                DurationSeconds = reader.GetInt32(reader.GetOrdinal("DurationSeconds")),
                                AlarmCount = reader.GetInt32(reader.GetOrdinal("AlarmCount"))
                            });
                        }
                    }
                }
            }

            return report;
        }






        public async Task<StaleAlarmReportResponse> GetStaleAlarmReportAsync(
         AlarmReportRequest request,
         CancellationToken cancellationToken = default)
        {
            //if (request == null)
            //    throw new ArgumentNullException(nameof(request));

            //if (request.StartDate == default)
            //    throw new ArgumentException("StartDate is required.");

            //if (request.EndDate.HasValue &&
            //    request.EndDate.Value <= request.StartDate)
            //{
            //    throw new ArgumentException(
            //        "EndDate must be greater than StartDate.");
            //}

            

            // Same behavior as stored procedure:
            // if EndDate is NULL, SP sets it to StartDate + 1 day.
            var endDate = request.EndDate ??
                          request.StartDate.AddDays(1);
            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(cancellationToken);

            var parameters = new DynamicParameters();

            parameters.Add(
                "@PlantId",
                request.PlantId,
                DbType.Int32);

            parameters.Add(
                "@AreaId",
                request.AreaId,
                DbType.Int32);

            parameters.Add(
                "@ConsoleId",
                request.ConsoleId,
                DbType.Int32);

            parameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            parameters.Add(
                "@EndDate",
                endDate,
                DbType.DateTime2);

            parameters.Add("@TableName", tableName,DbType.String);

            using var multi = await connection.QueryMultipleAsync(
                new CommandDefinition(
                    "dbo.usp_GetStaleAlarmReport",
                    parameters,
                    commandTimeout: 1200,
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            // Result Set 1
            var consoleWise =
                (await multi.ReadAsync<StaleAlarmConsoleDto>())
                .ToList();

            // Result Set 2
            var areaWise =
                (await multi.ReadAsync<StaleAlarmAreaDto>())
                .ToList();

            // Result Set 3
            var plantWise =
                (await multi.ReadAsync<StaleAlarmPlantDto>())
                .ToList();

            // Result Set 4
            var summary =
                await multi.ReadFirstOrDefaultAsync<StaleAlarmSummaryDto>();

            // Result Set 5
            var allStaleAlarms =
                (await multi.ReadAsync<StaleAlarmDetailDto>())
                .ToList();

            return new StaleAlarmReportResponse
            {
                ConsoleWise = consoleWise,
                AreaWise = areaWise,
                PlantWise = plantWise,
                Summary = summary ?? new StaleAlarmSummaryDto(),
                AllStaleAlarms = allStaleAlarms
            };
        }






        // ============================================================
        // 1. Flood By Plant / Area / Console
        // ============================================================

        public async Task<IReadOnlyList<AlarmFloodHierarchyResponse>>
            GetAlarmFloodByHierarchyAsync(
                AlarmReportRequest request,
                CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));



            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(ct);


            var parameters = new DynamicParameters();

            parameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            parameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            parameters.Add(
                "@PlantId",
                request.PlantId,
                DbType.Int32);

            parameters.Add(
                "@AreaId",
                request.AreaId,
                DbType.Int32);

            parameters.Add(
                "@ConsoleId",
                request.ConsoleId,
                DbType.Int32);
            parameters.Add("@TableName", tableName, DbType.String);



            var command = new CommandDefinition(
                commandText:
                    "dbo.usp_CalcAlarmFloodEventsByHierarchy",

                parameters: parameters,
                commandTimeout: 1200,
                commandType: CommandType.StoredProcedure,

                cancellationToken: ct);


            var result =
                await connection.QueryAsync<AlarmFloodHierarchyResponse>(
                    command);


            return result.ToList();
        }


        // ============================================================
        // 2. Flood List - No Grouping / No Filter
        // ============================================================

        public async Task<IReadOnlyList<AlarmFloodListResponse>>
            GetAlarmFloodListAsync(
                AlarmReportRequest request,
                CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(ct);

            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            var parameters = new DynamicParameters();

            parameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            parameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            parameters.Add("@TableName", tableName, DbType.String);

            var command = new CommandDefinition(
                commandText:
                    "dbo.usp_GetAlarmFloodList",

                parameters: parameters,
                commandTimeout: 1200,
                commandType: CommandType.StoredProcedure,

                cancellationToken: ct);


            var result =
                await connection.QueryAsync<AlarmFloodListResponse>(
                    command);


            return result.ToList();
        }

        public async Task<AlarmFloodReportResponse> GetAlarmFloodReportAsync(
    AlarmReportRequest request,
    CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            // ValidateDates(request.StartDate, request.EndDate);
            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";


            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(ct);

            // ============================================================
            // 1. Hierarchy Flood
            // ============================================================

            var hierarchyParameters = new DynamicParameters();

            hierarchyParameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            hierarchyParameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            hierarchyParameters.Add(
                "@PlantId",
                request.PlantId,
                DbType.Int32);

            hierarchyParameters.Add(
                "@AreaId",
                request.AreaId,
                DbType.Int32);

            hierarchyParameters.Add(
                "@ConsoleId",
                request.ConsoleId,
                DbType.Int32);
           
            hierarchyParameters.Add("@TableName", tableName, DbType.String);
            var hierarchyCommand = new CommandDefinition(
                "dbo.usp_CalcAlarmFloodEventsByHierarchy",
                hierarchyParameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 1200,
                cancellationToken: ct);


            var hierarchyResult =
                await connection.QueryAsync<AlarmFloodHierarchyResponse>(
                    hierarchyCommand);


            // ============================================================
            // 2. Overall Flood
            // ============================================================

            var overallParameters = new DynamicParameters();

            overallParameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            overallParameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            overallParameters.Add("@TableName", tableName, DbType.String);


            var overallCommand = new CommandDefinition(
                "dbo.usp_GetAlarmFloodList",
                overallParameters,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct);


            var overallResult =
                await connection.QueryAsync<AlarmFloodListResponse>(
                    overallCommand);


            // ============================================================
            // 3. Combined Response
            // ============================================================

            return new AlarmFloodReportResponse
            {
                Hierarchy = hierarchyResult.ToList(),
                Overall = overallResult.ToList()
            };
        }
        // ============================================================
        // Validation
        // ============================================================

        private static void ValidateDates(
            DateTime startDate,
            DateTime? endDate)
        {
            if (startDate == default)
                throw new ArgumentException(
                    "StartDate is required.");

            if (endDate == default)
                throw new ArgumentException(
                    "EndDate is required.");

            if (endDate <= startDate)
                throw new ArgumentException(
                    "EndDate must be greater than StartDate.");
        }





        public async Task<IReadOnlyList<AlarmPriorityReportResponse>>
       GetAlarmPriorityReportAsync(
           AlarmReportRequest request,
           CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.StartDate == default)
                throw new ArgumentException(
                    "StartDate is required.");

            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";
            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(ct);

            var parameters = new DynamicParameters();

            parameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            parameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            parameters.Add(
                "@PlantId",
                request.PlantId,
                DbType.Int32);

            parameters.Add(
                "@AreaId",
                request.AreaId,
                DbType.Int32);

            parameters.Add(
                "@ConsoleId",
                request.ConsoleId,
                DbType.Int32);
            parameters.Add("@TableName", tableName, DbType.String);
            var command = new CommandDefinition(
                commandText: "dbo.usp_GetAlarmPriorityReport",
                parameters: parameters,
                commandTimeout: 1200,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct);

            var result = await connection.QueryAsync<AlarmPriorityReportResponse>(
                command);

            return result.ToList();
        }


        public async Task<IReadOnlyList<AlarmEventDetailResponse>>
    GetAlarmEventDetailsAsync(
        AlarmReportRequest request,
        CancellationToken ct = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.StartDate == default)
                throw new ArgumentException("StartDate is required.");

            if (request.EndDate.HasValue &&
                request.EndDate.Value <= request.StartDate)
            {
                throw new ArgumentException(
                    "EndDate must be greater than StartDate.");
            }

            // Generate table name
            int collectorNo = _configurationService.getCollectorNo(request.CollectionId);
            string tableName = $"Collector_{collectorNo}";

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync(ct);

            // ----------------------------------------------------
            // DEBUG 1 - Database
            // ----------------------------------------------------

            var dbInfo = await connection.QuerySingleAsync<dynamic>(
                @"SELECT
              DB_NAME() AS DatabaseName,
              @@SERVERNAME AS ServerName");

            Console.WriteLine(
                $"Database = {dbInfo.DatabaseName}");

            Console.WriteLine(
                $"Server = {dbInfo.ServerName}");

            // ----------------------------------------------------
            // DEBUG 2 - Request values
            // ----------------------------------------------------

            Console.WriteLine(
                $"StartDate = {request.StartDate:yyyy-MM-dd HH:mm:ss.fff}");

            Console.WriteLine(
                $"EndDate = {request.EndDate:yyyy-MM-dd HH:mm:ss.fff}");

            Console.WriteLine(
                $"PlantId = {request.PlantId}");

            Console.WriteLine(
                $"AreaId = {request.AreaId}");

            Console.WriteLine(
                $"ConsoleId = {request.ConsoleId}");

            Console.WriteLine(
                $"CollectionName = '{request.CollectionName}'");

            Console.WriteLine(
                $"CollectionId = {request.CollectionId}");

            Console.WriteLine(
                $"TableName = '{tableName}'");

            // ----------------------------------------------------
            // DEBUG 3 - Table exists?
            // ----------------------------------------------------

            var objectId = await connection.ExecuteScalarAsync<int?>(
                @"SELECT OBJECT_ID(@TableName)",
                new
                {
                    TableName = $"dbo.{tableName}"
                });

            Console.WriteLine(
                $"Table ObjectId = {objectId}");

            // ----------------------------------------------------
            // Parameters
            // ----------------------------------------------------

            var endDate =
                request.EndDate ?? request.StartDate.AddDays(1);

            var parameters = new DynamicParameters();

            parameters.Add(
                "@StartDate",
                request.StartDate,
                DbType.DateTime2);

            parameters.Add(
                "@EndDate",
                request.EndDate,
                DbType.DateTime2);

            parameters.Add(
                "@PlantId",
                request.PlantId > 0
                    ? request.PlantId
                    : null,
                DbType.Int32);

            parameters.Add(
                "@AreaId",
                request.AreaId > 0
                    ? request.AreaId
                    : null,
                DbType.Int32);

            parameters.Add(
                "@ConsoleId",
                request.ConsoleId > 0
                    ? request.ConsoleId
                    : null,
                DbType.Int32);

            parameters.Add(
                "@TableName",
                tableName,
                DbType.String);

            // ----------------------------------------------------
            // Execute SP
            // ----------------------------------------------------

            var command = new CommandDefinition(
                commandText: "dbo.usp_GetAlarmEventDetails",
                parameters: parameters,
                commandTimeout: 1200,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct);

            var result =
                await connection.QueryAsync<dynamic>(command);

            var rows = result.ToList();

            Console.WriteLine(
                $"SP returned = {rows.Count} rows");

            // ----------------------------------------------------
            // Mapping
            // ----------------------------------------------------

            return rows.Select(x => new AlarmEventDetailResponse
            {
                PlantId = x.PlantId,
                PlantName = x.PlantName,

                AreaId = x.AreaId,
                AreaName = x.AreaName,

                ConsoleId = x.ConsoleId,
                ConsoleName = x.ConsoleName,

                SourceName = x.SourceName,
                EventTimeStamp = x.EventTimeStamp,

                ServerName = x.ServerName,

                Priority = x.Priority,

                Message = x.Message,

                ConditionName = x.ConditionName,

                SubConditionName = x.SubConditionName,

                AlarmClass = x.AlarmClass,

                Active = x.Active,
                Acked = x.Acked

            }).ToList();
        }



        //    public async Task<IReadOnlyList<AlarmEventDetailResponse>>
        //    GetAlarmEventDetailsAsync(
        //        AlarmReportRequest request,
        //        CancellationToken ct = default)
        //    {
        //        if (request == null)
        //            throw new ArgumentNullException(nameof(request));

        //        if (request.StartDate == default)
        //            throw new ArgumentException(
        //                "StartDate is required.");

        //        if (request.EndDate.HasValue &&
        //            request.EndDate.Value <= request.StartDate)
        //        {
        //            throw new ArgumentException(
        //                "EndDate must be greater than StartDate.");
        //        }
        //        string tableName = $"{request.CollectionName}_{request.CollectionId}";
        //        try
        //        {
        //            await using var connection =
        //                new SqlConnection(connectionString);

        //            await connection.OpenAsync(ct);

        //            var parameters = new DynamicParameters();

        //            parameters.Add(
        //                "@StartDate",
        //                request.StartDate,
        //                DbType.DateTime2);

        //            parameters.Add(
        //                "@EndDate",
        //                request.EndDate,
        //                DbType.DateTime2);

        //            parameters.Add(
        //                "@PlantId",
        //                request.PlantId,
        //                DbType.Int32);

        //            parameters.Add(
        //                "@AreaId",
        //                request.AreaId,
        //                DbType.Int32);

        //            parameters.Add(
        //                "@ConsoleId",
        //                request.ConsoleId,
        //                DbType.Int32);
        //            parameters.Add("@TableName", tableName, DbType.String);
        //            var command = new CommandDefinition(
        //    commandText: "dbo.usp_GetAlarmEventDetails",
        //    parameters: parameters,
        //    commandType: CommandType.StoredProcedure,
        //    cancellationToken: ct);
        //            var result =
        //await connection.QueryAsync<dynamic>(command);

        //            var list = result.ToList();

        //            //_logger.LogInformation(
        //            //    "SP returned {Count} rows",
        //            //    list.Count);

        //            return list
        //                .Select(x => new AlarmEventDetailResponse
        //                {
        //                    PlantId = x.PlantId,
        //                    PlantName = x.PlantName,
        //                    AreaId = x.AreaId,
        //                    AreaName = x.AreaName,
        //                    ConsoleId = x.ConsoleId,
        //                    ConsoleName = x.ConsoleName,
        //                    SourceName = x.SourceName,
        //                    EventTimeStamp = x.EventTimeStamp,
        //                    ServerName = x.ServerName,
        //                    Priority = x.Priority,
        //                    Message = x.Message,
        //                    ConditionName = x.ConditionName,
        //                    SubConditionName = x.SubConditionName,
        //                    AlarmClass = x.AlarmClass,
        //                    Active = x.Active,
        //                    Acked = x.Acked
        //                })
        //                .ToList();
        //        }
        //        catch (Exception ex)
        //        {
        //            //_logger.LogError(
        //            //    ex,
        //            //    "Error retrieving alarm event details.");

        //            throw;
        //        }
        //    }
    }
}

