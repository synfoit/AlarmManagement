using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("ConsoleMaster")]
    public class ConsoleMaster
    {
        [Key]
        public int ConsoleId { get; set; }
        public int AreaId { get; set; }
        public string ConsoleName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; }
        public int CreatedBy { get; set; }
        public int UpdatedBy { get; set; }

    }
}
