namespace AlarmManagementAPI.Models
{
    public record CriticalAlarmDto(
    long Id,
    string SourceTable,
    long? EventId,
    int? CollectorId,
    string? SourceName,
    string? ServerName,
    DateTime? EventTimeStamp,
    int? Severity,
    string? Priority,
    string? Message,
    string? ConditionName,
    string? SubConditionName,
    string? AlarmClass,
    bool? Active,
    bool? Acked,
    bool IsCritical = true);
}
