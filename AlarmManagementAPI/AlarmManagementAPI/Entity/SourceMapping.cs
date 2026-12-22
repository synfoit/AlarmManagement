using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("SourceMapping")]
    public class SourceMapping
    {
        [Key]
        public int SourceMappingId { get; set; }

        public int ConsoleId { get; set; }
        public string SourceName { get; set; }

        public int CollectorId { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }

        public int CreatedBy { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public int? UpdatedBy { get; set; }
    }
}
