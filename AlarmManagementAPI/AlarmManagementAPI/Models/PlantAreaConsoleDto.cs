namespace AlarmManagementAPI.Models
{
    public class PlantAreaConsoleDto
    {
        public string PlantName { get; set; }
        public string AreaName { get; set; }
        public string ConsoleName { get; set; }
    }



    public class PlantHierarchyDto
    {
        public string PlantName { get; set; }
        public List<AreaHierarchyDto> Areas { get; set; } = new();
    }

    public class AreaHierarchyDto
    {
        public string AreaName { get; set; }
        public List<string> Consoles { get; set; } = new();
    }
}
