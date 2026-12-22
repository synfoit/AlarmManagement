namespace AlarmManagementAPI.Dtos
{
    public class TagMasterDto
    {
      
        public List<TagDto> TagNameList { get; set; }
        public int CollectorId { get; set; } // Assuming this is a foreign key to a collection entity

    }

    public class TagDto
    {
        public int TagId { get; set; }          // 0 for create
        public string TagName { get; set; }
      
    }
}
