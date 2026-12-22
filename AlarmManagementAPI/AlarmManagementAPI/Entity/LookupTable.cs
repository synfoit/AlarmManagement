namespace AlarmManagementAPI.Entity;


public class LookupTable
{
    public int Id { get; set; }

    public string LookupName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreateDate { get; set; } = DateTime.UtcNow;

    public ICollection<LookupTableDetail> Details { get; set; }
        = new List<LookupTableDetail>();
}


public class LookupTableDetail
{
    public int Id { get; set; }

    public int LookupTableId { get; set; }

    public string SourceValue { get; set; } = string.Empty;

    public string TargetValue { get; set; } = string.Empty;

    public string DataType { get; set; } = string.Empty;

    public LookupTable LookupTable { get; set; } = null!;
}