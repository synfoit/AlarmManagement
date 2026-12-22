using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    
    public class AlarmMaster
    {
      
        public int AlarmId { get; set; }
        public string AlarmName { get; set; }
        public string AlarmDescription { get; set; }
        public int PlantId { get; set; }
        public int AreaId { get; set; }
        public int ConsoleId { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; }
        public int CreatedBy { get; set; }
        public int UpdatedBy { get; set; }
    }
}
