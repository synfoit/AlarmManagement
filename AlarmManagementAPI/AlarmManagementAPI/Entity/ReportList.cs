using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("ReportList")]
    public class ReportList
    {
        [Key]
        public int ReportId { get; set; }
        public string? ReportName { get; set; }

        public DateTime? CreateDate { get; set; }
        public int? CreateBy { get; set; }
        public int? UpdateBy { get; set; }
        public DateTime? UpdateDate { get; set; }

    }
}
