namespace AlarmManagementAPI.Models
{
        public class AlarmRationalizationResponse
        {
            public PeriodSummaryDto Summary { get; set; } = new();

            public List<ChatteringDto> ChatteringAlarms { get; set; } = new();

            public List<StandingDto> StandingAlarms { get; set; } = new();

            public List<BadActorDto> BadActors { get; set; } = new();

            public List<PriorityDistributionDto> PriorityDistribution { get; set; } = new();

            public List<PriorityTrendModel> AlarmTrend { get; set; } = new();
        }


        public class PeriodSummaryDto
        {
            public string DurationType { get; set; } = string.Empty;

            public DateTime CurrentStartDate { get; set; }

            public DateTime CurrentEndDate { get; set; }

            public DateTime PreviousStartDate { get; set; }

            public DateTime PreviousEndDate { get; set; }

            public long CurrentAlarmCount { get; set; }

            public long PreviousAlarmCount { get; set; }

            public decimal CurrentAlarmRate { get; set; }

            public decimal PreviousAlarmRate { get; set; }

            public decimal AlarmRateChangePercentage { get; set; }

            public decimal AlarmCountChangePercentage { get; set; }
        }


        public class ChatteringDto
        {
            public string? SourceName { get; set; }

            public long CurrentChatteringCount { get; set; }

            public long PreviousChatteringCount { get; set; }

            public long CountChange { get; set; }
        }


        public class StandingDto
        {
            public string? SourceName { get; set; }

            public decimal CurrentStandingHours { get; set; }

            public decimal PreviousStandingHours { get; set; }

            public decimal DurationChangeHours { get; set; }
        }


        public class BadActorDto
        {
            public string? SourceName { get; set; }

            public long CurrentAlarmCount { get; set; }

            public long PreviousAlarmCount { get; set; }

            public decimal ChangePercentage { get; set; }
        }


        public class PriorityDistributionDto
        {
            public string? Priority { get; set; }

            public long CurrentCount { get; set; }

            public long PreviousCount { get; set; }

            public decimal CurrentPercentage { get; set; }

            public decimal PreviousPercentage { get; set; }
        }


        public class AlarmTrendDto
        {
            public int TrendValue { get; set; }

            public string? TrendLabel { get; set; }

            public long CurrentAlarmCount { get; set; }

            public long PreviousAlarmCount { get; set; }
        }

    public class PriorityTrendModel
    {
        public int TrendValue { get; set; }

        public string TrendLabel { get; set; } = string.Empty;

        public long CurrentCriticalCount { get; set; }
        public long CurrentHighCount { get; set; }
        public long CurrentMediumCount { get; set; }
        public long CurrentLowCount { get; set; }
        public long CurrentTotalCount { get; set; }

        public long CurrentAlarmRate { get; set; }
        public long PreviousCriticalCount { get; set; }
        public long PreviousHighCount { get; set; }
        public long PreviousMediumCount { get; set; }
        public long PreviousLowCount { get; set; }
        public long PreviousTotalCount { get; set; }

        public long PreviousAlarmRate { get; set; }
    }
}

