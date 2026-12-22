using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using System.Data;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public class ConsoleMasterService : IConsoleMasterService
    {
        IDbConnection _connection;
        ILogger<PlantMasterConfigurationService> _logger;
        ApplicationDbContext _ApplicationDbContext;
        ApplicationDbContext _appliationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public ConsoleMasterService(IDbConnection connection, ILogger<PlantMasterConfigurationService> logger, ApplicationDbContext ApplicationDbContext, ApplicationDbContext appliationDbContext, IHttpContextAccessor httpContextAccessor)
        {
            _connection = connection;
            _logger = logger;
            _ApplicationDbContext = ApplicationDbContext;
            _appliationDbContext = appliationDbContext;
            _httpContextAccessor = httpContextAccessor;
        }


        #region Console Master

        public ConsoleMaster CreateConsole(ConsoleDto console)
        {
            int userId = Convert.ToInt32(
                _httpContextAccessor.HttpContext?
                    .User.FindFirst("UserId")?.Value ?? "0");

            // CREATE
            if (console.ConsoleId == 0)
            {
                // Check Area
                var area = _ApplicationDbContext.AreaMaster
                    .FirstOrDefault(x =>
                        x.AreaId == console.AreaId &&
                        x.IsActive);

                if (area == null)
                    throw new Exception(
                        $"Area with ID '{console.AreaId}' does not exist.");

                // Duplicate Console
                var existing = _ApplicationDbContext.ConsoleMaster
                    .FirstOrDefault(x =>
                        x.AreaId == console.AreaId &&
                        x.ConsoleName == console.ConsoleName &&
                        x.IsActive);

                if (existing != null)
                    throw new Exception(
                        $"Console '{console.ConsoleName}' already exists in this area.");

                var consoleMaster = new ConsoleMaster
                {
                    AreaId = console.AreaId,
                    ConsoleName = console.ConsoleName,
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    CreatedBy = userId
                };

                _ApplicationDbContext.ConsoleMaster.Add(consoleMaster);
                _ApplicationDbContext.SaveChanges();

                return consoleMaster;
            }

            // UPDATE
            var existingConsole = _ApplicationDbContext.ConsoleMaster
                .FirstOrDefault(x =>
                    x.ConsoleId == console.ConsoleId);

            if (existingConsole == null)
                throw new Exception(
                    $"Console with ID '{console.ConsoleId}' does not exist.");

            var duplicateConsole = _ApplicationDbContext.ConsoleMaster
                .FirstOrDefault(x =>
                    x.ConsoleId != console.ConsoleId &&
                    x.AreaId == console.AreaId &&
                    x.ConsoleName == console.ConsoleName &&
                    x.IsActive);

            if (duplicateConsole != null)
                throw new Exception(
                    $"Console '{console.ConsoleName}' already exists in this area.");

            existingConsole.AreaId = console.AreaId;
            existingConsole.ConsoleName = console.ConsoleName;
            existingConsole.UpdatedDate = DateTime.Now;
            existingConsole.UpdatedBy = userId;

            _ApplicationDbContext.SaveChanges();

            return existingConsole;
        }


        public List<ConsoleMaster> GetAllConsoles()
        {
            return _ApplicationDbContext.ConsoleMaster
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConsoleId)
                .ToList();
        }


        public List<ConsoleMaster> GetConsolesByAreaId(int areaId)
        {
            return _ApplicationDbContext.ConsoleMaster
                .Where(x =>
                    x.AreaId == areaId &&
                    x.IsActive)
                .OrderBy(x => x.ConsoleId)
                .ToList();
        }


        public ConsoleMaster GetConsoleById(int consoleId)
        {
            return _ApplicationDbContext.ConsoleMaster
                .FirstOrDefault(x =>
                    x.ConsoleId == consoleId);
        }


        public bool DeleteConsole(int consoleId)
        {
            var existing = _ApplicationDbContext.ConsoleMaster
                .FirstOrDefault(x =>
                    x.ConsoleId == consoleId);

            if (existing == null)
                return false;

            existing.IsActive = false;
            existing.UpdatedDate = DateTime.Now;

            int userId = Convert.ToInt32(
                _httpContextAccessor.HttpContext?
                    .User.FindFirst("UserId")?.Value ?? "0");

            existing.UpdatedBy = userId;

            _ApplicationDbContext.SaveChanges();

            return true;
        }

        #endregion
    }
}
