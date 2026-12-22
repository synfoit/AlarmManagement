using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using System.Data;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public class AreaMasterService : IAreaMasterService
    {

        IDbConnection _connection;
        ILogger<PlantMasterConfigurationService> _logger;
        ApplicationDbContext _ApplicationDbContext;
        ApplicationDbContext _appliationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public AreaMasterService(IDbConnection connection, ILogger<PlantMasterConfigurationService> logger, ApplicationDbContext ApplicationDbContext, ApplicationDbContext appliationDbContext, IHttpContextAccessor httpContextAccessor)
        {
            _connection = connection;
            _logger = logger;
            _ApplicationDbContext = ApplicationDbContext;
            _appliationDbContext = appliationDbContext;
            _httpContextAccessor = httpContextAccessor;
        }

        public AreaMaster CreateArea(AreaDto area)
        {
            int userId = Convert.ToInt32(
                _httpContextAccessor.HttpContext?
                    .User.FindFirst("UserId")?.Value ?? "0");

            // CREATE
            if (area.AreaId == 0)
            {
                // Check Plant
                var plant = _ApplicationDbContext.PlantMaster
                    .FirstOrDefault(x =>
                        x.PlantId == area.PlantId &&
                        x.IsActive);

                if (plant == null)
                    throw new Exception(
                        $"Plant with ID '{area.PlantId}' does not exist.");

                // Duplicate Area
                var existing = _ApplicationDbContext.AreaMaster
                    .FirstOrDefault(x =>
                        x.PlantId == area.PlantId &&
                        x.AreaName == area.AreaName &&
                        x.IsActive);

                if (existing != null)
                    throw new Exception(
                        $"Area '{area.AreaName}' already exists in this plant.");

                var areaMaster = new AreaMaster
                {
                    PlantId = area.PlantId,
                    AreaName = area.AreaName,
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    CreatedBy = userId
                };

                _ApplicationDbContext.AreaMaster.Add(areaMaster);
                _ApplicationDbContext.SaveChanges();

                return areaMaster;
            }

            // UPDATE
            var existingArea = _ApplicationDbContext.AreaMaster   
                .FirstOrDefault(x => x.AreaId == area.AreaId);

            if (existingArea == null)
                throw new Exception(
                    $"Area with ID '{area.AreaId}' does not exist.");

            var duplicateArea = _ApplicationDbContext.AreaMaster
                .FirstOrDefault(x =>
                    x.AreaId != area.AreaId &&
                    x.PlantId == area.PlantId &&
                    x.AreaName == area.AreaName &&
                    x.IsActive);

            if (duplicateArea != null)
                throw new Exception(
                    $"Area '{area.AreaName}' already exists in this plant.");

            existingArea.PlantId = area.PlantId;
            existingArea.AreaName = area.AreaName;
            existingArea.UpdatedDate = DateTime.Now;
            existingArea.UpdatedBy = userId;

            _ApplicationDbContext.SaveChanges();

            return existingArea;
        }


        public List<AreaMaster> GetAllAreas()
        {
            return _ApplicationDbContext.AreaMaster
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.AreaId)
                .ToList();
        }


        public List<AreaMaster> GetAreasByPlantId(int plantId)
        {
            return _ApplicationDbContext.AreaMaster
                .Where(x =>
                    x.PlantId == plantId &&
                    x.IsActive)
                .OrderBy(x => x.AreaId)
                .ToList();
        }


        public AreaMaster GetAreaById(int areaId)
        {
            return _ApplicationDbContext.AreaMaster
                .FirstOrDefault(x => x.AreaId == areaId);
        }


        public bool DeleteArea(int areaId)
        {
            var existing = _ApplicationDbContext.AreaMaster
                .FirstOrDefault(x => x.AreaId == areaId);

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

        
    }
}
