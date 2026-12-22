namespace AlarmManagementAPI.Models;


    public class ShiftAlarmSummary
    {
        public int ShiftNo { get; set; }
        public string ShiftName { get; set; } = string.Empty;

        public int AlarmCount { get; set; }

        // Flood-related
        public int AlarmFloodEventGenerateCount { get; set; }          // number of flood EPISODES in the shift
        
        public int TotalFloodMinutes { get; set; }          // total minutes the shift spent "in flood"
        public decimal FloodConditionPercentage { get; set; } // % of shift duration spent in flood

        // Stale / Standing
        public int StandingAlarmCount { get; set; }

        // Chattering
        public int ChatteringSourceCount { get; set; }

        // Priority breakdown
        public int CriticalPriorityCount { get; set; }
        public int HighPriorityCount { get; set; }
        public int MediumPriorityCount { get; set; }
        public int LowPriorityCount { get; set; }
    }

    public class BadActor
    {
        public int ShiftNo { get; set; }
        public int BadActorRank { get; set; }
        public string SourceName { get; set; } = string.Empty;

        
    }


public class FloodEvent
{
    public int ShiftNo { get; set; }
    public int FloodEventID { get; set; }
    public DateTime FloodStart { get; set; }
    public DateTime FloodEnd { get; set; }
    public int DurationMinutes { get; set; }
    public int FloodedBuckets { get; set; }
    public int PeakAlarmCount { get; set; }
}

public class ChatteringSource
{
    public int ShiftNo { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public int ChatteringCount { get; set; }
}


public class ShiftWiseAlarmReport
{
    public DateTime SelectedDate { get; set; }

    public List<ShiftAlarmSummary> ShiftSummaries { get; set; } = new();
    public List<BadActor> BadActors { get; set; } = new();
    public List<FloodEvent> FloodEvents { get; set; } = new();
    public List<ChatteringSource> ChatteringSources { get; set; } = new();
}