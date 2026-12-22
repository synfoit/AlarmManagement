//using System.ComponentModel.DataAnnotations;
using Dapper.Contrib.Extensions;
using System;
namespace AlarmManagementAPI.Entity
{
    [Table("BCCMail")]
    public class BCCMail
    {
        [Key]
        public int Id { get; set; }
        public int AutoMailId { get; set; }

        public string BCCEMail { get; set; }
        public bool Isactive { get; set; }
        public DateTime? CreateDate { get; set; }
        public int? CreateBy { get; set; }
        public int? UpdateBy { get; set; }
        public DateTime? UpdateDate { get; set; }
    }













    public class BCCMailDto
    {
      
        //public int Id { get; set; }
        //public int AutoMailId { get; set; }

        public string BCCEMail { get; set; }
        
    }
}
