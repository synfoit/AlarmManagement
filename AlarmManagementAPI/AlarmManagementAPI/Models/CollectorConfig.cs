using AlarmManagementAPI.Dtos;

namespace AlarmManagementAPI.Models;


// Mirrors the CHECK constraint on dbo.CollectorConfiguration.SourceType exactly.
// If you add a source type, update both the enum and the SQL CHECK constraint together.
public enum SourceType
{
    SqlPoll,
    SqlCdc,
    OpcAE,
    Mqtt,
    Rest,
    File
}

public class CollectorConfiguration
{
    public int CollectorId { get; set; }
    public string CollectorName { get; set; } = default!;
    public int CollectorNo { get; set; }
    public SourceType SourceType { get; set; }
    public string ConnectionJson { get; set; } = default!;
    public int? PollIntervalSeconds { get; set; }
    public int BatchSize { get; set; } = 5000;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDateTime { get; set; }
    public DateTime? UpdatedDateTime { get; set; }
    public int CreatedBy    { get; set; }
    public int? UpdatedBy { get; set; }
}

// Input for create - no CollectorId, timestamps, or IsActive (always starts active).
public class CollectorConfigurationCreateDto
{
    public string CollectorName { get; set; } = default!;

    public int CollectorNo { get; set; }
    public SourceType SourceType { get; set; }
    public string ConnectionJson { get; set; }
    public int? PollIntervalSeconds { get; set; }
    public int BatchSize { get; set; } = 5000;
}

public class ArchiveConfigDto
{
    public int Id { get; set; }
    public int CollectorId { get; set; }
    public string TableQuery { get; set; } = string.Empty;
    public string KeyColumn { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDateTime { get; set; }
    public DateTime? UpdatedDateTime { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? UpdatedBy { get; set; }
}

public class CreateArchiveConfigRequest
{
    public int CollectorId { get; set; }
    public string TableQuery { get; set; } = string.Empty;
    public string KeyColumn { get; set; } = string.Empty;
    public string CreateBy { get; set; } = string.Empty;
}
public class CollectorConfigurationData
{
    public int CollectorId { get; set; }
    public string CollectorName { get; set; } = default!;

    public int CollectorNo { get; set; }

}
// Input for update - includes IsActive since updates can reactivate/deactivate.
public class CollectorConfigurationUpdateDto : CollectorConfigurationCreateDto
{
    public bool IsActive { get; set; } = true;
}
