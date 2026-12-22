using AlarmManagementAPI.Entity;
namespace AlarmManagementAPI.Models
{
    public class AutomailDetail
    {
        public int Id { get; set; }

        //public DateTime StartDateTime { get; set; }
        public string FromEmail { get; set; }
        public string FromPassword { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public DateTime LastSendDateTime { get; set; }
        public int CollectorId { get; set; }
        public string ReportFormat { get; set; }
        
        public bool ShouldSendNow { get; set; }        
        public List<CCMailDto> CCMailL { get; set; }
        public List<BCCMailDto> BCCMailL { get; set; }
        public List<ToMailDto> ToMailL { get; set; }

        public List<ReportListDTO> ReportList { get; set; }

    }
}
