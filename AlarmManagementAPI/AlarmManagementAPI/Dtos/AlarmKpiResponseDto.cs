namespace AlarmManagementAPI.Dtos
{
    public class AlarmKpiDto
    {
        public int TotalAlarmActivations { get; set; }

        public decimal? MTTA_Minutes { get; set; }

        public decimal? MTTR_Minutes { get; set; }

        public int AcknowledgedAlarms { get; set; }

        public int UnacknowledgedAlarms { get; set; }

        public int ResolvedAlarms { get; set; }

        public int UnresolvedAlarms { get; set; }

        public decimal AlarmRatePerHour { get; set; }
    }


    public class StandingAlarmDto
    {
        public Guid? EventID { get; set; }

        public string? SourceName { get; set; }

        public string? ConditionName { get; set; }

        public string? SubConditionName { get; set; }

        public DateTime ActiveSince { get; set; }

        public int StandingMinutes { get; set; }

        public int? Severity { get; set; }

        public string? Priority { get; set; }

        public bool Acked { get; set; }

        public string? Message { get; set; }

        public string? GroupPath { get; set; }
    }


    public class ChatteringAlarmDto
    {
        public string? SourceName { get; set; }

        public string? ConditionName { get; set; }

        public string? SubConditionName { get; set; }

        public int StateChangeCount { get; set; }

        public DateTime FirstChange { get; set; }

        public DateTime LastChange { get; set; }

        public int DurationSeconds { get; set; }
    }

    public class BadActorAlarmDto
    {
        public string? SourceName { get; set; }

        public string? ConditionName { get; set; }

        public string? SubConditionName { get; set; }

        public int AlarmCount { get; set; }

        public int UnacknowledgedCount { get; set; }

        public int UnresolvedCount { get; set; }

        public decimal? AvgMTTA_Minutes { get; set; }

        public decimal? AvgMTTR_Minutes { get; set; }
    }
    public class AlarmRateHourDto
    {
        public DateTime AlarmHour { get; set; }

        public int AlarmCount { get; set; }
    }
    public class AlarmKpiResponseDto
    {
        public AlarmKpiDto? Summary { get; set; }

        public List<StandingAlarmDto> StandingAlarms { get; set; }
            = new();

        public List<ChatteringAlarmDto> ChatteringAlarms { get; set; }
            = new();

        public List<BadActorAlarmDto> BadActors { get; set; }
            = new();

        public List<AlarmRateHourDto> AlarmRateByHour { get; set; }
            = new();
    }
}
