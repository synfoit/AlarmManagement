
namespace AlarmManagementAPI.Models
{
    public class AlarmKPIResponse
    {
        public List<AlarmKPIResult> KPI { get; set; } = new();
        public List<TopAlarmResult> Top10BadActors { get; set; } = new();
        public List<ChatteringAlarmResult> ChatteringAlarms { get; set; } = new();
        public List<StandingStaleAlarmResult> StandingStaleAlarms { get; set; } = new();
        public List<AlarmRateResult> AlarmRate { get; set; } = new();
    }

    public class AlarmKPIResult
    {
        public string KPI { get; set; } = string.Empty;
        public string Target { get; set; } = string.Empty;
        public decimal AsFound { get; set; }
        public string Evaluation { get; set; } = string.Empty;
    }

    public class TopAlarmResult
    {
        public string? SourceName { get; set; }
        public long AlarmCount { get; set; }
    }

    public class ChatteringAlarmResult
    {
        public string? SourceName { get; set; }
        public int ChatteringCount { get; set; }
    }
    public class FloodEventResult
    {
        public int FloodEventID { get; set; }
        public DateTime FloodStart { get; set; }
        public DateTime FloodEnd { get; set; }
        public int DurationMinutes { get; set; }
        public int FlaggedInstants { get; set; }
        public int PeakAlarmCount { get; set; }
    }
    public class FloodAlarmResult
    {
        public string? SourceName { get; set; }
        public long FloodAlarmCount { get; set; }
        public int FloodPeriodCount { get; set; }
        public DateTime? FirstFloodTime { get; set; }
        public DateTime? LastFloodTime { get; set; }
    }


    public class StandingStaleAlarmResult
    {
        public string? SourceName { get; set; }
        public DateTime AlarmStartTime { get; set; }
        public DateTime? AlarmClearTime { get; set; }    
        public decimal HoursActive { get; set; }
        public string Tier { get; set; } = string.Empty;
    }


    public class AlarmRateResult
    {
        public DateTime? HourStart { get; set; }
        public DateTime? HourEnd { get; set; }

        public decimal AlarmCount { get; set; }
    }
}