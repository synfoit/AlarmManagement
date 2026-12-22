namespace AlarmManagementAPI.Entity;
public class TargetField
{
    public int TargetFieldId { get; set; }
    public string TargetFieldName { get; set; } = string.Empty;
    public string TargetFiledDataType { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreateDate { get; set; }
    public string? CreateBy { get; set; }
    public string? UpdateBy { get; set; }
    public DateTime? UpdateDate { get; set; }
}

public class TargetFieldSaveDto
{
    public string TargetFieldName { get; set; } = string.Empty;
    public string TargetFiledDataType { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string? User { get; set; }          // goes to CreateBy / UpdateBy
}


