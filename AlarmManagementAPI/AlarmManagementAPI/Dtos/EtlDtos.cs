namespace AlarmManagementAPI.Dtos;


public sealed record SourceSchemaRequest(
    int CollectorId,
    string Schema,
    string Table);

public sealed record SourceColumnDto(
    string Name,
    string DataType,
    bool IsNullable);

public sealed class MappingDto
{
    public string SourceColumn { get; set; } = "";
    public string TargetColumn { get; set; } = "";
    public List<RuleDto> Rules { get; set; } = new();
}

public sealed class RuleDto
{
    public string Type { get; set; } = "Keep";
    public Dictionary<string, string> Parameters { get; set; } = [];
}

public sealed class EtlConfigurationDto
{
    public int Id { get; set; }
    public int CollectorId { get; set; }
    public string CollectorName { get; set; }
    public bool IncrementalLoad { get; set; }
    public string? WatermarkColumn { get; set; }
    public List<MappingDto> Mappings { get; set; } = [];
}

public sealed record PreviewRequest(
    int ConfigurationId,
    int SampleSize = 20);

public sealed record PreviewResponse(
    int TotalRows,
    List<Dictionary<string, object?>> Rows,
    List<string> Errors);

public sealed record EtlExecutionResult(
    Guid ExecutionId,
    string Status,
    int RowsRead,
    int RowsInserted,
    int RowsSkipped,
    int RowsFailed,
    string? Error);