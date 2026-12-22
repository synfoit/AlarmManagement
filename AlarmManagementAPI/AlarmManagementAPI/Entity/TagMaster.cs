using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("TagMaster")]
    public class TagMaster
    {
        [Key]
        public int TagId { get; set; }
        public string TagName { get; set; }

        public int CollectorId { get; set; } // Assuming this is a foreign key to a collection entity
        public bool IsActive { get; set; }
        public int? CreateBy { get; set; }
        public DateTime CreateDate { get; set; }
        public int? UpdateBy { get; set; }
        public DateTime? UpdateDate { get; set; }
    }
}
