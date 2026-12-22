
public class AlarmEvent
{
    public int id { get; set; }
    // LiteDB auto id

    public Guid EventID { get; set; }
    public int CollectorId { get; set; }
    public string? SourceName { get; set; }
    public string? ServerName { get; set; }
    public DateTime EventTimeStamp { get; set; }
    public int? Priority { get; set; }
    public string? Message { get; set; }
    public string? ConditionName { get; set; }
    public string? SubConditionName { get; set; }
    public int? Severity { get; set; }
    public string? AlarmClass { get; set; }
    public bool Active { get; set; }
    public bool Acked { get; set; }
    public bool? Inserted { get; set; }
}
internal class LiteDBService
{
    public const string CollectionName = "alarmvalues";

    // Change this if your files use a separator, e.g. "_" -> PlantA_3.lite.db
    private const string NameIdSeparator = "_";
    private const string FileExtension = ".lite.db";

    public static string GetTargetFolderPath()
    {
        return File.ReadAllText(
            Path.Combine(Environment.CurrentDirectory, "LiteDBDataStore.txt")).Trim();
    }

    public static string GetLiteDbFolder()
    {
        var folder = Path.Combine(Environment.CurrentDirectory, GetTargetFolderPath());
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);
        return folder;
    }

    // File name = CollectorName + CollectorId, e.g. "PlantA3.lite.db"
    public static string GetCollectorDbFilePath(string collectorName, int collectorId)
    {
        var safeName = string.Concat(
            (collectorName ?? string.Empty)
                .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

        var fileName = $"{safeName}{NameIdSeparator}{collectorId}{FileExtension}";
        return Path.Combine(GetLiteDbFolder(), fileName);
    }

    public static string BuildConnectionString(string filePath)
        => $"Filename={filePath};Connection=shared;";
}