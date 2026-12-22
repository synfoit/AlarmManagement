using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AlarmManagementAPI.Repository
{
    public class AlarmKPIRepository : IAlarmKPIRepository
    {
        private readonly IConfiguration _configuration;
        private readonly string connectionString;
        private readonly ICollectorConfigurationService _configurationRepository;
        public AlarmKPIRepository(ICollectorConfigurationService configurationRepository,IConfiguration configuration)
        {
            _configurationRepository = configurationRepository;
            _configuration = configuration;
            connectionString =
                _configuration.GetConnectionString("AlarmDatabase");
        }
      
        public async Task<AlarmKPIResponse> GetAlarmKPIAsync(DateTime selectedDate, int CollectorId, string CollectorName)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            int collectorNo= _configurationRepository.getCollectorNo(CollectorId);
            string tableName = $"Collector_{collectorNo}";
            var parameters = new DynamicParameters();
            parameters.Add("@SelectedDate", selectedDate, DbType.DateTime2);
            parameters.Add("@TableName", tableName, DbType.String);

            using var multi = await connection.QueryMultipleAsync(
                "dbo.sp_GetAlarmKPI",
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 120);

            var kpi = (await multi.ReadAsync<AlarmKPIResult>()).ToList();
            var top10Alarms = (await multi.ReadAsync<TopAlarmResult>()).ToList();
            var chatteringAlarms = (await multi.ReadAsync<ChatteringAlarmResult>()).ToList();
            var standingStaleAlarms = (await multi.ReadAsync<StandingStaleAlarmResult>()).ToList();
            var hourlyAlarmRates = (await multi.ReadAsync<AlarmRateResult>()).ToList();

            return new AlarmKPIResponse
            {
                KPI = kpi,
                Top10BadActors = top10Alarms,
                ChatteringAlarms = chatteringAlarms,
                StandingStaleAlarms = standingStaleAlarms,
                AlarmRate = hourlyAlarmRates
            };
        }


        public async Task<AlarmRationalizationResponse>
            GetDashboardAsync(
                string DurationType, DateTime? StartDate, DateTime? EndDate,int CollectorId, string CollectorName)
        {
          

            await using var connection =
                new SqlConnection(connectionString);
            int collectorNo = _configurationRepository.getCollectorNo(CollectorId);
            string tableName = $"Collector_{collectorNo}";
            await connection.OpenAsync();
           
            var parameters = new DynamicParameters();

            parameters.Add(
                "@DurationType",
                DurationType,
                DbType.String);

            parameters.Add(
                "@EndDate",
                EndDate,
                DbType.Date);
            parameters.Add(
                "@StartDate",
                StartDate,
                DbType.Date);
            parameters.Add("@TableName", tableName, DbType.String);

            using var multi =
                await connection.QueryMultipleAsync(
                    "dbo.sp_GetAlarmRationalizationDashboard",
                 parameters,
                    commandType:
                        CommandType.StoredProcedure,
                    commandTimeout: 120);


            // =================================================
            // RESULT SET 1
            // Period Summary
            // =================================================

            var summary =
                await multi.ReadFirstOrDefaultAsync<
                    PeriodSummaryDto>();


            // =================================================
            // RESULT SET 2
            // Chattering
            // =================================================

            var chattering =
                (await multi.ReadAsync<
                    ChatteringDto>())
                .ToList();


            // =================================================
            // RESULT SET 3
            // Standing
            // =================================================

            var standing =
                (await multi.ReadAsync<
                    StandingDto>())
                .ToList();


            // =================================================
            // RESULT SET 4
            // Bad Actors
            // =================================================

            var badActors =
                (await multi.ReadAsync<
                    BadActorDto>())
                .ToList();


            // =================================================
            // RESULT SET 5
            // Priority Distribution
            // =================================================

            var priority =
                (await multi.ReadAsync<
                    PriorityDistributionDto>())
                .ToList();


            // =================================================
            // RESULT SET 6
            // Alarm Trend
            // =================================================

            var trend =
                (await multi.ReadAsync<
                    PriorityTrendModel>())
                .ToList();


            return new AlarmRationalizationResponse
            {
                Summary = summary ?? new PeriodSummaryDto(),

                ChatteringAlarms = chattering,

                StandingAlarms = standing,

                BadActors = badActors,

                PriorityDistribution = priority,

                AlarmTrend = trend
            };
        }

                        
        public async Task<ShiftWiseAlarmReport> GetShiftWiseAlarmSummary(
           DateTime selectedDate, int CollectorId, string CollectorName
           )
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            int collectorNo = _configurationRepository.getCollectorNo(CollectorId);
            string tableName = $"Collector_{collectorNo}";
            var parameters = new DynamicParameters();
            parameters.Add("@SelectedDate", selectedDate.Date, DbType.Date);            
            parameters.Add("@TableName", tableName, DbType.String);
            var command = new CommandDefinition(
                "dbo.usp_ShiftWiseAlarmSummary1",
                parameters,
                commandType: CommandType.StoredProcedure);

            using var multi = await connection.QueryMultipleAsync(command);

            var report = new ShiftWiseAlarmReport
            {
                SelectedDate = selectedDate.Date,
                ShiftSummaries = (await multi.ReadAsync<ShiftAlarmSummary>()).AsList(),
                BadActors = (await multi.ReadAsync<BadActor>()).AsList(),
                FloodEvents = (await multi.ReadAsync<FloodEvent>()).AsList(),
                ChatteringSources = (await multi.ReadAsync<ChatteringSource>()).AsList()
            };

            return report;
        }
    }
}