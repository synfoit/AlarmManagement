using static System.Runtime.InteropServices.JavaScript.JSType;

namespace AlarmManagementAPI.Entity
{
    public class CollectorStatus
    {
      public int  CollectorId { get; set; }
      public Guid? LastProcessedEventId { get; set; }
      public DateTime? LastRunTime { get; set; }
    }
}
