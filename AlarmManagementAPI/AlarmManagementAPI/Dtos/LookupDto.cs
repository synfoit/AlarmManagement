namespace AlarmManagementAPI.DTOs;

public class LookupDetailDto
{
    public int Id { get; set; }

    public string SourceValue { get; set; } = string.Empty;

    public string TargetValue { get; set; } = string.Empty;

    public string DataType { get; set; } = string.Empty;
}

public class LookupCreateUpdateDto
{
    public string LookupName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public List<LookupDetailDto> Details { get; set; } = new();
}

public class LookupResponseDto
{
    public int Id { get; set; }

    public string LookupName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreateDate { get; set; }

    public List<LookupDetailDto> Details { get; set; } = new();
}