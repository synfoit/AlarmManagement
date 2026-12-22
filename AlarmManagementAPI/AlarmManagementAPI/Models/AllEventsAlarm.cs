namespace AlarmManagementAPI.Models;
/// <summary>
/// Maps 1:1 to the columns returned by dbo.sp_GetAlarms.
/// Property names match column names so Dapper can auto-map.
/// </summary>
public class AlarmEvent
{    
    
    public string? SourceName { get; set; }    
    public string? ServerName { get; set; }
    public DateTime EventTimeStamp { get; set; }

    public string? Priority { get; set; }
    public string? Message { get; set; }
    public string? ConditionName { get; set; }
    public string? SubConditionName { get; set; }
    public string? AlarmClass { get; set; }
    public bool Active { get; set; }
    public bool Acked { get; set; }
    
    public bool IsCritical { get; set; }
    
}
public class AlarmEventDetailResponse
{
    public int? PlantId { get; set; }
    public string? PlantName { get; set; }

    public int? AreaId { get; set; }
    public string? AreaName { get; set; }

    public int? ConsoleId { get; set; }
    public string? ConsoleName { get; set; }

    public string? SourceName { get; set; }

    public DateTime EventTimeStamp { get; set; }

    public string? ServerName { get; set; }

    public string? Priority { get; set; }

    public string? Message { get; set; }

    public string? ConditionName { get; set; }

    public string? SubConditionName { get; set; }

    public string? AlarmClass { get; set; }

    public bool? Active { get; set; }

    public bool? Acked { get; set; }
}
public class AlarmSummary
{
    public int ActiveCount { get; set; }
    public int UnackedCount { get; set; }
    public int CriticalPriorityCount { get; set; }
    public int TotalCount { get; set; }
}

public class AlarmQuery
{
    public int CollectorId { get; set; }
    public string CollectorName { get; set; } = string.Empty;
    public int Top { get; set; } = 500;
    public bool? ActiveOnly { get; set; }
    public bool? AckedFilter { get; set; }
    public string? Search { get; set; }
    public string SortBy { get; set; } = "time"; // "time" or "priority"
}
