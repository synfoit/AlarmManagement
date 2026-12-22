namespace AlarmManagementAPI.Models
{
    

        public class AlarmReportRequest
        {
            public int? PlantId { get; set; }
            public int? AreaId { get; set; }
            public int? ConsoleId { get; set; }
            public DateTime StartDate { get; set; }

            // Nullable: if not supplied, the SP defaults to StartDate + 1 day
            public DateTime? EndDate { get; set; }

            public int CollectionId { get; set; }

            public string CollectionName { get; set; }
        // public string TableName { get; set; } = "AllEvent"; // Default to AllEvent if not specified
    }

        // ---------- Result set 1: Console-wise summary ----------
        public class ConsoleChatteringSummary
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; }

            public int AreaId { get; set; }
            public string AreaName { get; set; }

            public int ConsoleId { get; set; }
            public string ConsoleName { get; set; }

            public int ChatteringCount { get; set; }
            public int ChatteringAlarmCount { get; set; }

            public DateTime FirstChatteringTime { get; set; }
            public DateTime LastChatteringTime { get; set; }
        }

        // ---------- Result set 2: Area-wise summary ----------
        public class AreaChatteringSummary
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; }

            public int AreaId { get; set; }
            public string AreaName { get; set; }

            public int ChatteringCount { get; set; }
            public int ChatteringAlarmCount { get; set; }

            public DateTime FirstChatteringTime { get; set; }
            public DateTime LastChatteringTime { get; set; }
        }

        // ---------- Result set 3: Plant-wise summary ----------
        public class PlantChatteringSummary
        {
            public int PlantId { get; set; }
            public string PlantName { get; set; }

            public int ChatteringCount { get; set; }
            public int ChatteringAlarmCount { get; set; }

            public DateTime FirstChatteringTime { get; set; }
            public DateTime LastChatteringTime { get; set; }
        }

        // ---------- Result set 4: All chattering alarms, unfiltered (raw AllEvent basis) ----------
        public class RawChatteringAlarm
        {
            public string SourceName { get; set; }
            public string ConditionName { get; set; }

            public DateTime ChatterStartTime { get; set; }
            public DateTime ChatterEndTime { get; set; }

            public int DurationSeconds { get; set; }
            public int AlarmCount { get; set; }
        }

        // ---------- Wrapper returned to the controller / client ----------
        public class ChatteringAlarmReport
        {
            public List<ConsoleChatteringSummary> ConsoleWise { get; set; } = new List<ConsoleChatteringSummary>();
            public List<AreaChatteringSummary> AreaWise { get; set; } = new List<AreaChatteringSummary>();
            public List<PlantChatteringSummary> PlantWise { get; set; } = new List<PlantChatteringSummary>();
            public List<RawChatteringAlarm> AllChatteringAlarms { get; set; } = new List<RawChatteringAlarm>();
        }
    



        public class AlarmAutoReportRequest
        {
            public int? PlantId { get; set; }
            public int? AreaId { get; set; }
            public int? ConsoleId { get; set; }
            public DateTime StartDate { get; set; }
            // Nullable: if not supplied, the SP defaults to StartDate + 1 day
            public DateTime? EndDate { get; set; }
            public int CollectionId { get; set; }
            public string CollectionName { get; set; }
            public string ReportType { get; set; } = "Daily"; // Default to ChatteringAlarmReport if not specified
            public string ReportName { get; set; } 
    }
}
