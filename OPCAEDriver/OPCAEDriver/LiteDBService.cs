using LiteDB;

namespace OPCAEDriver
{
    public class AlarmEvent
    {
        //[BsonId]
        public int id { get; set; }

        public Guid EventID { get; set; }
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
        public static string GetLiteDbDatabaseFilePath()
        {
            return GetLiteDbDatabaseFilePath("float_data.lite.db");
        }

        // One LiteDB file per collector: alarm_data_{CollectorId}.lite.db
        public static string GetLiteDbDatabaseFilePath(int collectorId, string collectorName)
        {
            return GetLiteDbDatabaseFilePath($"{collectorName}_{collectorId}.lite.db");
        }

        private static string GetLiteDbDatabaseFilePath(string fileName)
        {
            string targetFolder = GetTargetFolderPath();

            string fileStore = Path.Combine(
                Environment.CurrentDirectory,
                targetFolder);

            if (!Directory.Exists(fileStore))
            {
                Directory.CreateDirectory(fileStore);
            }

            return Path.Combine(fileStore, fileName);
        }

        public static string GetTargetFolderPath()
        {
            string configFile = Path.Combine(
                Environment.CurrentDirectory,
                "LiteDBDataStore.txt");

            if (!File.Exists(configFile))
            {
                throw new FileNotFoundException(
                    "LiteDBDataStore.txt was not found.",
                    configFile);
            }

            return File.ReadAllText(configFile).Trim();
        }

        // Save alarms into the collector's own database file
        public static void SaveAlarmToDatabase(int collectorId,string collectorName, List<AlarmEvent> data)
        {
            if (data == null || data.Count == 0)
                return;

            string file = GetLiteDbDatabaseFilePath(collectorId, collectorName);

            using var db = new LiteDatabase($"Filename={file};Connection=shared;");

            var collection = db.GetCollection<AlarmEvent>("alarmvalues");

            collection.InsertBulk(data);

            collection.EnsureIndex(x => x.EventTimeStamp);
            collection.EnsureIndex(x => x.SourceName);
            collection.EnsureIndex(x => x.Active);
            collection.EnsureIndex(x => x.Acked);
        }

        // Old shared-file version, kept for compatibility
        public static void SaveAlarmToDatabase(List<AlarmEvent> data)
        {
            if (data == null || data.Count == 0)
                return;

            string file = GetLiteDbDatabaseFilePath();

            using var db = new LiteDatabase($"Filename={file};Connection=shared;");

            var collection = db.GetCollection<AlarmEvent>("alarmvalues");

            collection.InsertBulk(data);

            collection.EnsureIndex(x => x.EventTimeStamp);
            collection.EnsureIndex(x => x.SourceName);
            collection.EnsureIndex(x => x.Active);
            collection.EnsureIndex(x => x.Acked);
        }

        public static void SaveToDatabase(List<AlarmEvent> data)
        {
            if (data == null || data.Count == 0)
                return;

            string file = GetLiteDbDatabaseFilePath();

            using var db = new LiteDatabase($"Filename={file};Connection=shared;");

            var collection = db.GetCollection<AlarmEvent>("tagvalues");

            collection.InsertBulk(data);

            collection.EnsureIndex(x => x.EventTimeStamp);
        }
    }
}