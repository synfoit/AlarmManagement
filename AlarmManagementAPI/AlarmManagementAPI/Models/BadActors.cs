namespace AlarmManagementAPI.Models;
public class BadActorRow
{
    public string SourceName { get; set; } = string.Empty;
    public string Priority { get; set; }
    public int AlarmCount { get; set; }
    public decimal PercentOfTotal { get; set; }
    public int RankNo { get; set; }
    public long TotalAlarms { get; set; }
    public decimal Top10ContributionPercent { get; set; }
}

/// <summary>Full report payload returned to the client.</summary>
public class BadActorReportResult
{
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string RangeType { get; set; } = string.Empty;
    public long TotalAlarms { get; set; }
    public decimal Top10ContributionPercent { get; set; }
    public List<BadActorRow> Rows { get; set; } = new();
}