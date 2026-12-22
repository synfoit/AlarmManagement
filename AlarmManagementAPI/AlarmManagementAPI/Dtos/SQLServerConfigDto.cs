namespace AlarmManagementAPI.Dtos
{
    public class SQLServerConfigDto
    {
        public string DatabaseName { get; set; }        
        public string TableName { get; set; }
        public string SourceKeyColumn { get; set; }

        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string Server { get; set; }

        public bool IsWindowsAuthentication { get; set; }
    }
}
