namespace AlarmManagementAPI.Models
{
    public class AlarmRateReport
    {
        public class AlarmRateRequest
        {
            public int? PlantId { get; set; }
            public int? AreaId { get; set; }
            public int? ConsoleId { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
        }
        // ---- Row DTOs (one per result set) ----
        public class ConsoleWiseAlarmRate
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; } = string.Empty;
            public int AreaId { get; set; }
            public string AreaName { get; set; } = string.Empty;
            public int ConsoleId { get; set; }
            public string ConsoleName { get; set; } = string.Empty;
            public int HourNo { get; set; }
            public string HourRange { get; set; } = string.Empty;
            public int AlarmCount { get; set; }
            public decimal AlarmRatePerHour { get; set; }
        }

        public class AreaWiseAlarmRate
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; } = string.Empty;
            public int AreaId { get; set; }
            public string AreaName { get; set; } = string.Empty;
            public int HourNo { get; set; }
            public string HourRange { get; set; } = string.Empty;
            public int AlarmCount { get; set; }
            public decimal AlarmRatePerHour { get; set; }
        }

        public class PlantWiseAlarmRate
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; } = string.Empty;
            public int HourNo { get; set; }
            public string HourRange { get; set; } = string.Empty;
            public int AlarmCount { get; set; }
            public decimal AlarmRatePerHour { get; set; }
        }

        public class OverallAlarmRate
        {
            public int HourNo { get; set; }
            public string HourRange { get; set; } = string.Empty;
            public int AlarmCount { get; set; }
            public decimal AlarmRatePerHour { get; set; }
        }

        // ---- Combined response (all 4 result sets) ----
        public class AlarmRateReportResponse
        {
            public List<ConsoleWiseAlarmRate> ConsoleWise { get; set; } = new();
            public List<AreaWiseAlarmRate> AreaWise { get; set; } = new();
            public List<PlantWiseAlarmRate> PlantWise { get; set; } = new();
            public List<OverallAlarmRate> Overall { get; set; } = new();
        }
    }
}
