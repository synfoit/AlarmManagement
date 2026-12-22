namespace AlarmManagementAPI.Dtos;


public enum ReportType
{
    TopBadActors,
    ChatteringAlarms,
    StandingAlarms,
    AlarmFlood,
    AlarmRate,
    PriorityDistribution,
    KpiSummary,
    AllTagReport
}

public static class ReportTypeExtensions
{
    // Route-friendly slug, e.g. /api/reports/bad-actors
    public static string ToSlug(this ReportType type) => type switch
    {
        ReportType.TopBadActors => "bad-actors",
        ReportType.ChatteringAlarms => "chattering-alarms",
        ReportType.StandingAlarms => "standing-alarms",
        ReportType.AlarmFlood => "alarm-flood",
        ReportType.AlarmRate => "alarm-rate",
        ReportType.PriorityDistribution => "priority-distribution",
        ReportType.KpiSummary => "kpi-summary",
        ReportType.AllTagReport => "all-tags",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public static bool TryParseSlug(string slug, out ReportType type)
    {
        switch (slug.ToLowerInvariant())
        {
            case "bad-actors": type = ReportType.TopBadActors; return true;
            case "chattering-alarms": type = ReportType.ChatteringAlarms; return true;
            case "standing-alarms": type = ReportType.StandingAlarms; return true;
            case "alarm-flood": type = ReportType.AlarmFlood; return true;
            case "alarm-rate": type = ReportType.AlarmRate; return true;
            case "priority-distribution": type = ReportType.PriorityDistribution; return true;
            case "kpi-summary": type = ReportType.KpiSummary; return true;
            case "all-tags": type = ReportType.AllTagReport; return true;
            default: type = default; return false;
        }
    }

    // Which cadences a report supports (bad actors run at all three; most others are daily-only)
    
}
