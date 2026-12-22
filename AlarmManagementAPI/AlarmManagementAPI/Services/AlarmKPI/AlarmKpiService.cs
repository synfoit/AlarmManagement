using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Models; 
using AlarmManagementAPI.Repository;
using Dapper;
using System.Data;

namespace AlarmManagementAPI.Services.AlarmKPI
{
   public class AlarmKpiService : IAlarmKpiService
    {
        private readonly IDbConnection _connection;
        private readonly IAlarmKPIRepository _repository;

        public AlarmKpiService(IDbConnection connection, IAlarmKPIRepository repository)
        {
            _connection = connection;
            _repository = repository;
        }

        public async Task<AlarmKpiResponseDto> GetAlarmKpiAsync(
            DateTime fromDate,
            DateTime toDate,
            int standingMinutes = 30,
            int chatteringWindowMinutes = 10,
            int chatteringMinChanges = 5,
            int topBadActors = 10)
        {
            var parameters = new DynamicParameters();

            parameters.Add("@FromDate", fromDate);
            parameters.Add("@ToDate", toDate);

            parameters.Add(
                "@StandingMinutes",
                standingMinutes);

            parameters.Add(
                "@ChatteringWindowMinutes",
                chatteringWindowMinutes);

            parameters.Add(
                "@ChatteringMinChanges",
                chatteringMinChanges);

            parameters.Add(
                "@TopBadActors",
                topBadActors);


            using var multi = await _connection.QueryMultipleAsync(
                "dbo.sp_GetAlarmKPI",
                parameters,
                commandType: CommandType.StoredProcedure);


            var response = new AlarmKpiResponseDto();


            // Result 1
            response.Summary =
                await multi.ReadFirstOrDefaultAsync<AlarmKpiDto>();


            // Result 2
            response.StandingAlarms =
                (await multi.ReadAsync<StandingAlarmDto>())
                .ToList();


            // Result 3
            response.ChatteringAlarms =
                (await multi.ReadAsync<ChatteringAlarmDto>())
                .ToList();


            // Result 4
            response.BadActors =
                (await multi.ReadAsync<BadActorAlarmDto>())
                .ToList();


            // Result 5
            response.AlarmRateByHour =
                (await multi.ReadAsync<AlarmRateHourDto>())
                .ToList();


            return response;
        }


        public async Task<AlarmKPIResponse> GetAlarmKPIAsync(
            DateTime selectedDate, int CollectorId, string CollectorName)
        {
           

            return await _repository.GetAlarmKPIAsync(
                selectedDate, CollectorId, CollectorName);
        }
        public async Task<AlarmRationalizationResponse>
               GetDashboardAsync(
                  string DurationType, DateTime? StartDate, DateTime? EndDate, int CollectorId, string CollectorName)
        {
            


            var duration =
                DurationType?
                    .Trim()
                    .ToUpper();


            if (duration != "DAY" &&
                duration != "WEEK" &&
                duration != "MONTH")
            {
                throw new ArgumentException(
                    "DurationType must be DAY, WEEK or MONTH.");
            }


            if (StartDate == default)
            {
                throw new ArgumentException(
                    "StartDate is required.");
            }

            //if (EndDate == default)
            //{
            //    throw new ArgumentException(
            //        "EndDate is required.");
            //}

            DurationType = duration;


            return await _repository
                .GetDashboardAsync(DurationType,StartDate, EndDate , CollectorId, CollectorName);
        }

        public async Task<ShiftWiseAlarmReport> GetShiftWiseAlarmSummaryASC(
            DateTime selectedDate, int CollectorId, string CollectorName)
        {
            if (selectedDate == default)
            {
                throw new ArgumentException(
                    "SelectedDate is required.");
            }
            return await _repository
                .GetShiftWiseAlarmSummary(selectedDate, CollectorId, CollectorName);
        }



        public async Task<IReadOnlyList<AlarmEvent>> GetAlarmsAsync(AlarmQuery query, CancellationToken ct = default)
        {
           

            var parameters = new DynamicParameters();
            parameters.Add("@Top", query.Top);
            parameters.Add("@ActiveOnly", query.ActiveOnly);
            parameters.Add("@AckedFilter", query.AckedFilter);
            parameters.Add("@Search", string.IsNullOrWhiteSpace(query.Search) ? null : query.Search);
            parameters.Add("@SortBy", query.SortBy);

            var command = new CommandDefinition(
                "dbo.sp_GetAlarms",
                parameters,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct);

            var result = await _connection.QueryAsync<AlarmEvent>(command);
            return result.AsList();
        }

        public async Task<AlarmSummary> GetSummaryAsync(CancellationToken ct = default)
        {
            

            var command = new CommandDefinition(
                "dbo.sp_GetAlarmSummary",
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct);

            var summary = await _connection.QuerySingleOrDefaultAsync<AlarmSummary>(command);
            return summary ?? new AlarmSummary();
        }
    }
}
