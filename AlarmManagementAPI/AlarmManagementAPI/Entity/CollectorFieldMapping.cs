using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("CollectorFieldMapping")]
    public class CollectorFieldMapping
    {
        public int Id { get; set; }

        public int CollectorId { get; set; }

        public string SourceColumn { get; set; }

        public string DestinationColumn { get; set; }

        public string DataType { get; set; }
        public bool IsActive { get; set; }
    }
}
