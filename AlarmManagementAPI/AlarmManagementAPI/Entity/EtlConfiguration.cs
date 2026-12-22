namespace AlarmManagementAPI.Entity;


public sealed class EtlConfiguration
{
    public int Id { get; set; }
    
    public int CollectorId { get; set; }
    public string SourceSchema { get; set; } = "dbo";
    public string SourceTable { get; set; } = "";
    public string TargetTable { get; set; } = "RawAlarmEvent";
    public bool IncrementalLoad { get; set; }
    public string? WatermarkColumn { get; set; }

    public string? LastWatermarkValue { get; set; }
    public string MappingsJson { get; set; } = "[]";
    public int CurrentVersion { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.Now;
}

public sealed class EtlConfigurationVersion
{
    public long Id { get; set; }
    public int ConfigurationId { get; set; }
    public int Version { get; set; }
    public string ConfigurationJson { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.Now;
}

public sealed class EtlJobExecution
{
    public Guid Id { get; set; }
    public int ConfigurationId { get; set; }
    public int ConfigurationVersion { get; set; }
    public string Status { get; set; } = "Running";
    public int RowsRead { get; set; }
    public int RowsInserted { get; set; }
    public int RowsSkipped { get; set; }
    public int RowsFailed { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.Now;
    public DateTime? CompletedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }
}