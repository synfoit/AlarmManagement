namespace AlarmManagementAPI.Dtos
{
    public class ShiftMasterDto
    {
        public int ShiftId { get; set; }
        public string ShiftName { get; set; } = string.Empty;
        public TimeSpan StartTimeLocal { get; set; }
        public TimeSpan EndTimeLocal { get; set; }
       
    }
}
