using Dapper.Contrib.Extensions;
using System;

namespace AlarmManagementAPI.Entity
{
    [Table("ToMail")]
    public class ToMail
    {
        [Key]
        public int Id { get; set; }
        public int AutoMailId { get; set; }
        public string Tomail { get; set; }
        public bool Isactive { get; set; }
        public DateTime? CreateDate { get; set; }
        public int? CreateBy { get; set; }
        public int? UpdateBy { get; set; }
        public DateTime? UpdateDate { get; set; }
    }









    public class ToMailDto
    {
        
        //public int Id { get; set; }
        //public int AutoMailId { get; set; }
        public string Tomail { get; set; }
        
    }
}
