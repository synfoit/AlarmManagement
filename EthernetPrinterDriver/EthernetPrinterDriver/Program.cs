using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

class Program
{
    // Loaded from appsettings.json at startup
    static string ConnectionString = "";

    // Number of ColumnN columns in dbo.ProcessEventLogs (Column1..Column20)
    const int ColumnCount = 20;

    // Fallback for lines that do NOT match the date/time layout:
    // split on a tab or on 2+ spaces
    static readonly Regex GenericSplitter = new Regex(@"\t+|\s{2,}", RegexOptions.Compiled);

    // Line layout:
    //  1 date   2 time   3 tag   4 condition   5 status (optional)
    //  6 event type   7 event code   8 value   9 description
    static readonly Regex LineRegex = new Regex(
        @"^(\d{1,2}-[A-Za-z]{3}-\d{2})\s+(\d{2}:\d{2}:\d{2})\s+(\S+)\s+(\S+)\s+(?:(\S+)\s+)?([A-Za-z])\s+(\d{2})\s+(\S+)\s*(.*)$",
        RegexOptions.Compiled);

    static void Main()
    {
        try
        {
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            ConnectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection is missing in appsettings.json");

            using var connection = new SqlConnection(ConnectionString);
            connection.Open();

            foreach (var folder in GetFolders(connection))
            {
                Console.WriteLine($"Folder: {folder.Path} | Pattern: {folder.Pattern}");

                if (!Directory.Exists(folder.Path))
                {
                    Console.WriteLine($"Folder not found: {folder.Path}");
                    continue;
                }

                string[] files = Directory.GetFiles(folder.Path, folder.Pattern);
                Console.WriteLine($"Files found: {files.Length}");

                foreach (string file in files)
                {
                    if (IsAlreadyProcessed(connection, file))
                    {
                        Console.WriteLine($"Skipped (already imported): {file}");
                        continue;
                    }

                    ImportFile(connection, folder.Id, file);
                }
            }

            Console.WriteLine("Done.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    // Shape of the JSON stored in CollectorConfiguration.ConnectionJson
    // Example: {"FolderPath":"D:\\Data","FilePattern":"*"}
    class FolderConfig
    {
        public string? FolderPath { get; set; }
        public string? FilePattern { get; set; }
    }

    // Read active file collectors; folder path + pattern come from ConnectionJson
    static List<(int Id, string Path, string Pattern)> GetFolders(SqlConnection conn)
    {
        var list = new List<(int, string, string)>();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        using var cmd = new SqlCommand(
            "SELECT CollectorNo, ConnectionJson FROM dbo.CollectorConfiguration " +
            "WHERE SourceType = 'File' AND IsActive = 1",
            conn);
        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            int collectorId = reader.GetInt32(0);
            string json = reader.GetString(1);

            try
            {
                var cfg = JsonSerializer.Deserialize<FolderConfig>(json, options);

                if (cfg == null || string.IsNullOrWhiteSpace(cfg.FolderPath))
                {
                    Console.WriteLine($"Collector {collectorId}: FolderPath missing in ConnectionJson");
                    continue;
                }

                string pattern = string.IsNullOrWhiteSpace(cfg.FilePattern) ? "*" : cfg.FilePattern;
                list.Add((collectorId, cfg.FolderPath, pattern));
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"Collector {collectorId}: invalid ConnectionJson ({ex.Message})");
            }
        }

        return list;
    }

    // Has this file been imported before?
    static bool IsAlreadyProcessed(SqlConnection conn, string fullPath)
    {
        using var cmd = new SqlCommand(
            "SELECT COUNT(1) FROM dbo.ProcessedFiles WHERE FullPath = @p", conn);
        cmd.Parameters.AddWithValue("@p", fullPath);
        return (int)cmd.ExecuteScalar()! > 0;
    }

    // Register + parse + bulk insert in ONE transaction
    static void ImportFile(SqlConnection conn, int collectorNo, string filePath)
    {
        var info = new FileInfo(filePath);

        using SqlTransaction tx = conn.BeginTransaction();
        try
        {
            // 1. Register file (unique FullPath prevents duplicates)
            int fileId;
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.ProcessedFiles
                    (FolderId, FileName, FullPath, FileSize, LastWriteTime, RecordCount)
                OUTPUT INSERTED.FileId
                VALUES (@fo, @fn, @fp, @fs, @lw, 0)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@fo", collectorNo);
                cmd.Parameters.AddWithValue("@fn", info.Name);
                cmd.Parameters.AddWithValue("@fp", info.FullName);
                cmd.Parameters.AddWithValue("@fs", info.Length);
                cmd.Parameters.AddWithValue("@lw", info.LastWriteTime);
                fileId = (int)cmd.ExecuteScalar()!;
            }

            // 2. Parse file into columns
            DataTable table = ParseFile(filePath, fileId);

            // 3. Make sure the collector's table exists, then bulk insert into it
            EnsureTableExists(conn, tx, collectorNo);

            using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, tx))
            {
                bulk.DestinationTableName = "dbo.Collector_Row_" + collectorNo;
                bulk.BatchSize = 1000;
                bulk.BulkCopyTimeout = 300;

                foreach (DataColumn c in table.Columns)
                    bulk.ColumnMappings.Add(c.ColumnName, c.ColumnName);

                bulk.WriteToServer(table);
            }

            // 4. Save record count
            using (var cmd = new SqlCommand(
                "UPDATE dbo.ProcessedFiles SET RecordCount = @c WHERE FileId = @id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@c", table.Rows.Count);
                cmd.Parameters.AddWithValue("@id", fileId);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            Console.WriteLine($"Imported {table.Rows.Count} rows from {info.Name}");
        }
        catch (Exception ex)
        {
            tx.Rollback();   // file is NOT marked processed, so it is retried next run
            Console.WriteLine($"Failed {info.Name}: {ex.Message}");
        }
    }

    // Creates dbo.Collector_Row_<collectorNo> if it does not exist yet.
    // Runs inside the same transaction as the import.
    // The name is built from an int, so it is safe to place in the SQL text.
    static void EnsureTableExists(SqlConnection conn, SqlTransaction tx, int collectorNo)
    {
        string tableName = $"dbo.Collector_Row_{collectorNo}";

        var columns = new System.Text.StringBuilder();
        for (int i = 1; i <= ColumnCount; i++)
            columns.AppendLine($"        Column{i} NVARCHAR(500) NULL,");

        string sql = $@"
IF OBJECT_ID(N'{tableName}', N'U') IS NULL
BEGIN
    CREATE TABLE {tableName} (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        FileId INT NOT NULL,
{columns}        RawText NVARCHAR(MAX) NULL
    );

    CREATE INDEX IX_Collector_Row_{collectorNo}_FileId
        ON {tableName} (FileId);
END";

        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.ExecuteNonQuery();
    }

    // Column1 = date + time, Column2 = tag, Column3 = condition, Column4 = status,
    // Column5 = event type, Column6 = event code, Column7 = value, Column8 = description
    static DataTable ParseFile(string filePath, int fileId)
    {
        var table = new DataTable();
        table.Columns.Add("FileId", typeof(int));

        for (int i = 1; i <= ColumnCount; i++)
            table.Columns.Add($"Column{i}", typeof(string));

        table.Columns.Add("RawText", typeof(string));

        foreach (string rawLine in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(rawLine))
                continue;

            string line = rawLine.Trim();

            DataRow row = table.NewRow();
            row["FileId"] = fileId;
            row["RawText"] = rawLine;

            Match m = LineRegex.Match(line);

            if (!m.Success)
            {
                // Not a date/time line: split generically into Column1, Column2, ...
                string[] parts = GenericSplitter.Split(line);

                for (int i = 0; i < ColumnCount; i++)
                {
                    if (i >= parts.Length)
                    {
                        row[$"Column{i + 1}"] = DBNull.Value;
                    }
                    else if (i == ColumnCount - 1 && parts.Length > ColumnCount)
                    {
                        // More fields than columns: remainder goes into the last column
                        row[$"Column{i + 1}"] = string.Join("  ", parts.Skip(i));
                    }
                    else
                    {
                        row[$"Column{i + 1}"] = parts[i];
                    }
                }

                table.Rows.Add(row);
                continue;
            }

            string dateText = m.Groups[1].Value;
            string timeText = m.Groups[2].Value;

            // Date and time stored together in Column1 as yyyy-MM-dd HH:mm:ss
            string dateTime = DateTime.TryParseExact(
                    dateText + " " + timeText,
                    "d-MMM-yy HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsed)
                ? parsed.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                : dateText + " " + timeText;
            string priority1 = m.Groups[6].Value;                        // event type
            string priority2 = m.Groups[7].Value;
            string priority = priority1 + priority2; // event type + event code
            row["Column1"] = dateTime;
            row["Column2"] = m.Groups[3].Value;                        // tag
            row["Column3"] = m.Groups[4].Value;                        // condition
            row["Column4"] = m.Groups[5].Success                       // status (may be missing)
                ? m.Groups[5].Value : "NOTOK";
            row["Column5"] = priority;                       // event code
            row["Column6"] = m.Groups[8].Value;                        // value
            string description = m.Groups[9].Value.Trim();
            row["Column7"] = description.Length == 0
                ? DBNull.Value : description;                          // description

            table.Rows.Add(row);
        }

        return table;
    }
}