using System.Text.Json.Serialization;

namespace AlarmManagementAPI.Models
{
    public class StaleAlarmReportRequest
    {
        public int? PlantId { get; set; }
        public int? AreaId { get; set; }
        public int? ConsoleId { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; } 

       public int ActiveHours { get; set; } = 8; // Default to 8 hours if not provided
    }

    public class StaleAlarmReportResponse
    {
        public List<StaleAlarmConsoleDto> ConsoleWise { get; set; } = new();

        public List<StaleAlarmAreaDto> AreaWise { get; set; } = new();

        public List<StaleAlarmPlantDto> PlantWise { get; set; } = new();

        public StaleAlarmSummaryDto Summary { get; set; } = new();

        public List<StaleAlarmDetailDto> AllStaleAlarms { get; set; } = new();
    }

    public class StaleAlarmConsoleDto
    {
        public int PlantId { get; set; }
        public string PlantName { get; set; }

        public int AreaId { get; set; }
        public string AreaName { get; set; }

        public int ConsoleId { get; set; }
        public string ConsoleName { get; set; }

        public DateTime EventTimeStamp { get; set; }

        public string TagName { get; set; }
        public string AlarmName { get; set; }

        public string Priority { get; set; }
        public int? PriorityValue { get; set; }

        public string Duration { get; set; }
        public long DurationSeconds { get; set; }
    }

    public class StaleAlarmAreaDto
    {
        public int PlantId { get; set; }
        public string PlantName { get; set; }

        public int AreaId { get; set; }
        public string AreaName { get; set; }

        public DateTime EventTimeStamp { get; set; }

        public string TagName { get; set; }
        public string AlarmName { get; set; }
        public string Priority { get; set; }
        public int? PriorityValue { get; set; }

        public string Duration { get; set; }
        public long DurationSeconds { get; set; }
    }
    public class StaleAlarmPlantDto
    {
        public int PlantId { get; set; }
        public string PlantName { get; set; }

        public DateTime EventTimeStamp { get; set; }

        public string TagName { get; set; }
        public string AlarmName { get; set; }

        public string Priority { get; set; }
        public int? PriorityValue { get; set; }

        public string Duration { get; set; }
        public long DurationSeconds { get; set; }
    }

    public class StaleAlarmSummaryDto
    {
        public int TotalActivations { get; set; }

        public int StaleAlarmCount { get; set; }

        public decimal StalePercent { get; set; }

        public int DistinctStaleAlarms { get; set; }

        public int NotClearedCount { get; set; }

        public int ClearedLateCount { get; set; }

        public decimal TotalStaleHours { get; set; }

        public decimal AvgStaleHours { get; set; }

        public decimal MaxStaleHours { get; set; }
    }

    public class StaleAlarmDetailDto
    {
        public Guid EventID { get; set; }

        public string SourceName { get; set; }


        public DateTime AlarmStartTime { get; set; }

        public DateTime? AlarmClearTime { get; set; }

        public bool StillActive { get; set; }

        public decimal HoursActive { get; set; }

        public string StaleStatus { get; set; }
    }
}
