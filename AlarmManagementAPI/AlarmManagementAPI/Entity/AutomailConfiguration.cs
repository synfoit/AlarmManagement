
using Dapper.Contrib.Extensions;

using System;
namespace AlarmManagementAPI.Entity
{
    [Table("AutomailConfiguration")]
    public class AutomailConfiguration
    {
        [Key]
        public int Id { get; set; }
        public string FromEmail { get; set; }
        public string FromPassword { get; set; }

        public string Subject { get; set; }

        public string Body { get; set; }
        public string ReportFormat { get; set; }
        
  
        public DateTime? LastSendDateTime { get; set; }

        public bool Isactive { get; set; }
        public DateTime? CreateDate { get; set; }
        public int? CreateBy { get; set; }
        public int? UpdateBy { get; set; }
        public DateTime? UpdateDate { get; set; }
    }
}
