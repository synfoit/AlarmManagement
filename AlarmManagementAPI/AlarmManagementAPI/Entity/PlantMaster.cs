using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace AlarmManagementAPI.Entity
{
    [Table("PlantMaster")]
    public class PlantMaster
    {
        [Key]
        public int PlantId { get; set; }
        public string PlantName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; }
        public int CreatedBy { get; set; }
        public int UpdatedBy { get; set; }
    }
}
