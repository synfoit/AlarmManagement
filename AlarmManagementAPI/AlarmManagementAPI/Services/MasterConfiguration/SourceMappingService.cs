using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public class SourceMappingService : ISourceMappingService
    {
        private readonly ApplicationDbContext _ApplicationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<SourceMappingService> _logger;
        private readonly IDbConnection _connection;
        private readonly string connectionString;
        private readonly IConfiguration _configuration;
        public SourceMappingService(
            ApplicationDbContext ApplicationDbContext,
            IHttpContextAccessor httpContextAccessor,
            ILogger<SourceMappingService> logger,
            IDbConnection connection, IConfiguration configuration)
        {
            _ApplicationDbContext = ApplicationDbContext;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _connection = connection;
            _configuration = configuration;
            connectionString =
                _configuration.GetConnectionString("AlarmDatabase");
        }

        // GET ALL
        public List<SourceMapping> GetAllSourceMappings()
        {
            return _ApplicationDbContext.SourceMapping
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.SourceMappingId)
                .ToList();
        }


        public List<SourceMappindAddDto> GetSourceMappindAddDtos()
        {
            return _ApplicationDbContext.SourceMapping
                .Where(x => x.IsActive)
                .Select(x => new
                {
                    x.ConsoleId,
                    x.CollectorId,
                    x.SourceMappingId,
                    x.SourceName
                })
                .AsEnumerable() // switch to LINQ to Objects
                .GroupBy(x => x.ConsoleId)
                .Select(g => new SourceMappindAddDto
                {
                    ConsoleId = g.Key,
                    CollectorId = g.First().CollectorId,
                    SourceName = g.Select(x => new SourceDto
                    {
                        SourceMappingId = x.SourceMappingId,
                        SourceName = x.SourceName
                    }).ToList()
                })
                .ToList();
        }
        // GET BY ID
        public SourceMapping GetSourceMappingById(int consoleId)
        {
            return _ApplicationDbContext.SourceMapping
                .FirstOrDefault(x =>
                    x.ConsoleId == consoleId &&
                    x.IsActive);
        }

        // CREATE / UPDATE
        public List<SourceMapping> CreateSourceMapping(SourceMappindAddDto sourceMapping)
        {
            int userId = Convert.ToInt32(
                _httpContextAccessor.HttpContext?
                    .User.FindFirst("UserId")?.Value ?? "0");

            // =========================
            // CREATE
            // =========================

            if (sourceMapping.SourceName == null || !sourceMapping.SourceName.Any())
            {
                throw new Exception("At least one SourceName is required.");
            }

            var createdEntities = new List<SourceMapping>();

            foreach (var name in sourceMapping.SourceName.Distinct())
            {
                // Check duplicate for this ConsoleId + SourceName
                var existing = _ApplicationDbContext.SourceMapping
                    .FirstOrDefault(x =>
                        x.ConsoleId == sourceMapping.ConsoleId &&
                        x.SourceName == name.SourceName &&
                        x.IsActive);

                if (existing != null)
                {
                    throw new Exception(
                        $"Source mapping already exists for " +
                        $"Console '{sourceMapping.ConsoleId}' " +
                        $"and Source '{name}'.");
                }

                var entity = new SourceMapping
                {
                    ConsoleId = sourceMapping.ConsoleId,
                    CollectorId = sourceMapping.CollectorId,
                    SourceName = name.SourceName,
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    CreatedBy = userId
                };

                _ApplicationDbContext.SourceMapping.Add(entity);
                createdEntities.Add(entity);
            }

            _ApplicationDbContext.SaveChanges();

            return createdEntities;
        }


        public List<SourceMapping> UpdateSourceMapping(SourceMappindAddDto sourceMapping)
        {
            int userId = Convert.ToInt32(
                _httpContextAccessor.HttpContext?
                    .User.FindFirst("UserId")?.Value ?? "0");
            Removeconsole(sourceMapping.ConsoleId);
            var createdEntities = new List<SourceMapping>();

            foreach (var name in sourceMapping.SourceName.Distinct())
            {
                
                var entity = new SourceMapping
                {
                    ConsoleId = sourceMapping.ConsoleId,
                    SourceName = name.SourceName,
                    CollectorId = sourceMapping.CollectorId,
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    CreatedBy = userId
                };

                _ApplicationDbContext.SourceMapping.Add(entity);
                createdEntities.Add(entity);
            }

            _ApplicationDbContext.SaveChanges();

            return createdEntities;
        }
        // DELETE - SOFT DELETE
        public bool DeleteSourceMapping(int consoleId)
        {
            var result = Removeconsole(consoleId);

            return result;
        }

      
        public bool Removeconsole(int console)
        {
            int deletedCount = _ApplicationDbContext.SourceMapping
                .Where(x => x.ConsoleId == console)
                .ExecuteDelete();

            return deletedCount > 0;
        }

    }
}
