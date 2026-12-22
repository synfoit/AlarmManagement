using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
   

    public class CriticalTagService : IcriticalService
    {
        private readonly ApplicationDbContext _ApplicationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ICollectorConfigurationService _configService;
        private readonly IConfiguration _configuration;

        private const string ClaimSql = @"
        SELECT TOP (@Batch)
    Id,
    SourceTable,
    EventID,
    CollectorId,
    SourceName,
    ServerName,
    EventTimeStamp,
    Severity,
    Priority,
    [Message],
    ConditionName,
    SubConditionName,
    AlarmClass,
    Active,
    Acked
FROM dbo.AlarmNotifications
WHERE  CollectorId = @CollectorId
ORDER BY Id;";
       
        string connectionstring;
        public CriticalTagService(IConfiguration configuration,ApplicationDbContext context, IHttpContextAccessor httpContextAccessor, ICollectorConfigurationService CollectorConfigurationService)
        {
            _ApplicationDbContext = context;
            _httpContextAccessor = httpContextAccessor;
            _configService = CollectorConfigurationService;
            _configuration = configuration;
            connectionstring = _configuration.GetConnectionString("DefaultConnection");
        }

        private int GetUserId() =>
            Convert.ToInt32(_httpContextAccessor.HttpContext?
                .User.FindFirst("UserId")?.Value ?? "0");

        // READ ALL (active only, latest first)
        public List<TagMaster> GetAll()
        {
            return _ApplicationDbContext.TagMaster               
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.TagId)
                .ToList();
        }


        public List<TagMasterDto> GetDtoAll()
        {
            return _ApplicationDbContext.TagMaster               
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.TagId)
                .Select(x => new { x.CollectorId, x.TagId, x.TagName })   // fetch only needed columns
                .AsEnumerable()                                            // group in memory (safer across EF versions)
                .GroupBy(x => x.CollectorId)
                .Select(g => new TagMasterDto
                {
                    CollectorId = g.Key,
                    TagNameList = g.Select(t => new TagDto
                    {
                        TagId = t.TagId,
                        TagName = t.TagName
                    }).ToList()
                })
                .ToList();
        }
        // READ ONE
        public TagMaster GetById(int id)
        {
            return _ApplicationDbContext.TagMaster               
                .FirstOrDefault(x => x.TagId == id && x.IsActive);
        }

        // CREATE
        public List<TagMaster> Create(TagMasterDto dto)
        {

            var list = new List<TagMaster>();

            for (int i = 0; i < dto.TagNameList.Count; i++)
            {
                var name = dto.TagNameList[i].TagName?.Trim();
                bool exists = _ApplicationDbContext.TagMaster
                    .Any(x => x.TagName == name && x.IsActive);
                if (exists)
                    throw new InvalidOperationException($"Tag name '{name}' already exists.");
                var entity = new TagMaster
                {
                    CollectorId = dto.CollectorId,
                    TagName = name,
                    IsActive = true,
                    CreateBy = GetUserId(),
                    CreateDate = DateTime.Now
                };
                _ApplicationDbContext.TagMaster.Add(entity);
                list.Add(entity);
            }
            _ApplicationDbContext.SaveChanges();
            return list;
        }

       

        // UPDATE
        public List<TagMaster> Update(TagMasterDto dto)
        {

            RemoveTag(dto.CollectorId);
            var list = new List<TagMaster>();

            for (int i = 0; i < dto.TagNameList.Count; i++)
            {
                var name = dto.TagNameList[i].TagName?.Trim();
                //bool exists = _ApplicationDbContext.TagMaster
                //    .Any(x => x.TagName == name && x.IsActive);
                //if (exists)
                //    throw new InvalidOperationException($"Tag name '{name}' already exists.");
                var entity = new TagMaster
                {
                    CollectorId = dto.CollectorId,
                    TagName = name,
                    IsActive = true,
                    CreateBy = GetUserId(),
                    CreateDate = DateTime.Now
                };
                _ApplicationDbContext.TagMaster.Add(entity);
                list.Add(entity);
            }
            _ApplicationDbContext.SaveChanges();
            return list;
        }

        // DELETE (soft delete)
        public bool Delete(int id)
        {
            bool val=RemoveTag(id);
            return val;
        }

        public List<TagMasterDto> GetTagByCollectorId(int id)
        {
            return _ApplicationDbContext.TagMaster
                .Where(x => x.IsActive && x.CollectorId == id)
                .OrderByDescending(x => x.TagId)
                .Select(x => new { x.CollectorId, x.TagId, x.TagName })   // fetch only needed columns
                .AsEnumerable()                                            // group in memory (safer across EF versions)
                .GroupBy(x => x.CollectorId)
                .Select(g => new TagMasterDto
                {
                    CollectorId = g.Key,
                    TagNameList = g.Select(t => new TagDto
                    {
                        TagId = t.TagId,
                        TagName = t.TagName
                    }).ToList()
                })
                .ToList();
        }
        public async Task<List<string>> GetTagList(string collectorName, int collectorId)
        {
            var sources = new List<string>();

            try
            {
                await using var conn = new SqlConnection(connectionstring);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.usp_GetTagList", conn)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 3000
                };
               int CollectorNo= _configService.getCollectorNo(collectorId);
                string tableName = "Collector_" + CollectorNo;

                cmd.Parameters.Add("@TableName", SqlDbType.NVarChar, 100).Value = tableName.Trim();
              

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    sources.Add(reader.GetString(0));
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"Failed for {collectorName}_{collectorId}: {ex.Message}");
            }

            return sources;
        }


        public bool RemoveTag(int collectorId)
        {
            var entities = _ApplicationDbContext.TagMaster
                .Where(x => x.CollectorId == collectorId && x.IsActive)
                .ToList();

            if (entities.Count == 0)
                return false;

            _ApplicationDbContext.TagMaster.RemoveRange(entities);
            _ApplicationDbContext.SaveChanges();
            return true;
        }



        public async Task<List<CriticalAlarmDto>> CriticalAlarmData(int collectorId)
        {
            var list = new List<CriticalAlarmDto>();

            await using var conn = new SqlConnection(connectionstring);
            await conn.OpenAsync();

            await using var cmd = new SqlCommand(ClaimSql, conn);
            cmd.Parameters.AddWithValue("@Batch", 100);
            cmd.Parameters.AddWithValue("@CollectorId", collectorId);

            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                list.Add(new CriticalAlarmDto(
                    Id: r.GetInt64(r.GetOrdinal("Id")),
                    SourceTable: r.GetString(r.GetOrdinal("SourceTable")),
                    EventId: Get<long>(r, "EventID"),
                    CollectorId: Get<int>(r, "CollectorId"),
                    SourceName: GetStr(r, "SourceName"),
                    ServerName: GetStr(r, "ServerName"),
                    EventTimeStamp: Get<DateTime>(r, "EventTimeStamp"),
                    Severity: Get<int>(r, "Severity"),
                    Priority: GetStr(r, "Priority"),
                    Message: GetStr(r, "Message"),
                    ConditionName: GetStr(r, "ConditionName"),
                    SubConditionName: GetStr(r, "SubConditionName"),
                    AlarmClass: GetStr(r, "AlarmClass"),
                    Active: Get<bool>(r, "Active"),
                    Acked: Get<bool>(r, "Acked")));
            }
            return list;
        }
        private static string? GetStr(SqlDataReader r, string col)
        {
            var o = r.GetOrdinal(col);
            return r.IsDBNull(o) ? null : r.GetString(o);
        }

        private static T? Get<T>(SqlDataReader r, string col) where T : struct
        {
            var o = r.GetOrdinal(col);
            if (r.IsDBNull(o)) return null;
            return (T)Convert.ChangeType(r.GetValue(o), typeof(T));
        }

     
    }
}
