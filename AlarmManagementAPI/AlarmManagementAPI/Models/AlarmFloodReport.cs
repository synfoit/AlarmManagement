namespace AlarmManagementAPI.Models
{
    public class AlarmFloodHierarchyRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public int? PlantId { get; set; }
        public int? AreaId { get; set; }
        public int? ConsoleId { get; set; }

    }
    public class AlarmFloodReportResponse
    {
        public IReadOnlyList<AlarmFloodHierarchyResponse> Hierarchy { get; set; }
            = new List<AlarmFloodHierarchyResponse>();

        public IReadOnlyList<AlarmFloodListResponse> Overall { get; set; }
            = new List<AlarmFloodListResponse>();
    }
    public class AlarmFloodListRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int BucketMinutes { get; set; } = 10;
        public int FloodStartLimit { get; set; } = 10;
        public int FloodLowerLimit { get; set; } = 5;
    }


    public class AlarmFloodHierarchyResponse
    {
        public int PlantId { get; set; }
        public string? PlantName { get; set; }

        public int AreaId { get; set; }
        public string? AreaName { get; set; }

        public int ConsoleId { get; set; }
        public string? ConsoleName { get; set; }

        public int FloodEventID { get; set; }

        public DateTime FloodStart { get; set; }
        public DateTime FloodEnd { get; set; }

        public int DurationMinutes { get; set; }

        public int FloodedBuckets { get; set; }

        public int PeakAlarmCount { get; set; }

        public int FloodAlarmCount { get; set; }
    }


    public class AlarmFloodListResponse
    {
        public int FloodEventID { get; set; }

        public DateTime FloodStart { get; set; }
        public DateTime FloodEnd { get; set; }

        public int DurationMinutes { get; set; }

        public int FloodedBuckets { get; set; }

        public int FloodAlarmCount { get; set; }

        public int PeakAlarmCount { get; set; }

        public decimal PeakAlarmRatePerHour { get; set; }

        public decimal FloodConditionPercentage { get; set; }
    }
}
