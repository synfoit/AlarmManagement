namespace AlarmManagementAPI.Models
{
    public class AlarmPriorityReportResponse
    {
        public string? ReportLevel { get; set; }
        public string? Name { get; set; }
        public string Priority { get; set; }
        public string? PriorityName { get; set; }
        public string? SourceName { get; set; }
        public DateTime EventTimeStamp { get; set; }
    }


    public class AlarmPriorityReportRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public int? PlantId { get; set; }
        public int? AreaId { get; set; }
        public int? ConsoleId { get; set; }
    }
}
