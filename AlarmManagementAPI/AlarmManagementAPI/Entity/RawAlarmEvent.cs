using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlarmManagementAPI.Entity
{
    [Table("RawAlarmEvent")]
    public class RawAlarmEvent
    {
        [Key]
        public long RawEventID { get; set; }

        public string? SourceSystem { get; set; }

        public string? CollectorName { get; set; }

        [SourceColumn("EventID")]
        public string? SourceEventID { get; set; }

        [SourceColumn("SourceName")]
        public string? SourceName { get; set; }

        [SourceColumn("SourcePath")]
        public string? SourcePath { get; set; }

        [SourceColumn("EventTimeStamp")]
        public DateTime? EventTimeStamp { get; set; }

        [SourceColumn("EventType")]
        public string? EventType { get; set; }

        [SourceColumn("Severity")]
        public int? Severity { get; set; }

        [SourceColumn("Priority")]
        public string? Priority { get; set; }

        [SourceColumn("Message")]
        public string? Message { get; set; }

        [SourceColumn("ConditionName")]
        public string? ConditionName { get; set; }

        [SourceColumn("SubConditionName")]
        public string? SubConditionName { get; set; }

        [SourceColumn("AlarmClass")]
        public string? AlarmClass { get; set; }

        [SourceColumn("Active")]
        public bool? Active { get; set; }

        [SourceColumn("Acked")]
        public bool? Acked { get; set; }

        [SourceColumn("Shelved")]
        public bool? Shelved { get; set; }

        [SourceColumn("Disabled")]
        public bool? Disabled { get; set; }

        [SourceColumn("Suppressed")]
        public bool? Suppressed { get; set; }

        // Source column is PersonID
        [SourceColumn("PersonID")]
        public string? OperatorName { get; set; }

        // Source column is ComputerID
        [SourceColumn("ComputerID")]
        public string? ComputerName { get; set; }

        [SourceColumn("ServerName")]
        public string? ServerName { get; set; }

        [SourceColumn("UserComment")]
        public string? UserComment { get; set; }

        [SourceColumn("InputValue")]
        public string? InputValue { get; set; }

        [SourceColumn("LimitValue")]
        public string? LimitValue { get; set; }

        [SourceColumn("Quality")]
        public string? Quality { get; set; }

        public string? RawPayload { get; set; }

        public DateTime? ImportedOn { get; set; }

        public bool? IsProcessed { get; set; }

        public DateTime? ProcessedOn { get; set; }

        public string? ProcessError { get; set; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class SourceColumnAttribute : Attribute
    {
        public string Name { get; }

        public SourceColumnAttribute(string name)
        {
            Name = name;
        }
    }
}