namespace AlarmManagementAPI.Dtos
{
    public class SourceMappindAddDto
    {
       
        public int ConsoleId { get; set; } = 0;
        public int CollectorId { get; set; }
        public List<SourceDto> SourceName { get; set; } = new List<SourceDto>();
        
    }

    public class SourceDto
    {
        public int? SourceMappingId { get; set; }        
        public string SourceName { get; set; }
    }
}
