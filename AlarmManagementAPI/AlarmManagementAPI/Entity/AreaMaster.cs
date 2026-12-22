

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace AlarmManagementAPI.Entity
{

    [Table("AreaMaster")]
    public class AreaMaster
    {
        [Key]
        public int AreaId { get; set; }
        public int PlantId { get; set; }
        public string AreaName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; }
        public int CreatedBy { get; set; }
        public int UpdatedBy { get; set; }
    }
}
