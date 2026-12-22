using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using AlarmManagementAPI.Entity;
namespace AlarmManagementAPI.Models
{
    public class ReportScheduleResponse
    {
        public bool Success { get; set; }

        public string? Message { get; set; }

        public string? FilePath { get; set; }

        public DateTime GeneratedAt { get; set; }

        public int AlarmCount { get; set; }
    }


    public class ReportListDTO
    {
        public string? ReportName { get; set; }
        public int ReportId { get; set; }

        public int CollectorId { get; set; }
    }


    public class CollectorReportList
    {
        public int CollectorId { get; set; }
        public string CollectorName { get; set; } = default!;

        public List<ReportList> Reports { get; set; } = new List<ReportList>();
    }

    [Table("AutoMailReports")]
    public class AutoMailReports
    {
        [Key]
        public int Id { get; set; }
        public int AutoMailId { get; set; }
        public int ReportId { get; set; }

        public int CollectorId { get; set; }
        public DateTime CreateDate { get; set; }
        public DateTime UpdateDate { get; set; }
        public int CreateBy { get; set; }
        public bool Isactive { get; set; }
    }
}
