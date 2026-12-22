using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Services.AlarmKPI;
using System;
using System.Data;
using System.Data.SqlClient;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public class PlantMasterConfigurationService : IPlantMasterConfigurationService
    {
        IDbConnection _connection;
        ILogger<PlantMasterConfigurationService> _logger;
        ApplicationDbContext _ApplicationDbContext;
        ApplicationDbContext _appliationDbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PlantMasterConfigurationService(IDbConnection connection, ILogger<PlantMasterConfigurationService> logger, ApplicationDbContext ApplicationDbContext, ApplicationDbContext appliationDbContext, IHttpContextAccessor httpContextAccessor)
        {
            _connection = connection;
            _logger = logger;
            _ApplicationDbContext = ApplicationDbContext;
            _appliationDbContext = appliationDbContext;
            _httpContextAccessor = httpContextAccessor;
        }

        public PlantMaster Create(PlantDto plant)
        {
            PlantMaster plantMaster = new PlantMaster();
            if (plant.PlantId == 0)
            {
                var existing = _ApplicationDbContext.PlantMaster
     .FirstOrDefault(x =>
         x.PlantName == plant.PlantName &&
         x.IsActive);
                if (existing != null)
                    throw new Exception($"Plant with name '{plant.PlantName}' already exists.");

                plantMaster.PlantName = plant.PlantName;
                plantMaster.CreatedDate = DateTime.Now;
                plantMaster.IsActive = true;
                plantMaster.CreatedBy = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("UserId")?.Value ?? "0");
                _ApplicationDbContext.PlantMaster.Add(plantMaster);
                _ApplicationDbContext.SaveChanges();
                return plantMaster; // plantMaster.PlantId is now populated
            }
            else
            {
                var existing = _ApplicationDbContext.PlantMaster.Find(plant.PlantId);
                if (existing == null)
                    throw new Exception($"Plant with ID '{plant.PlantId}' does not exist.");

                existing.PlantName = plant.PlantName;

                existing.UpdatedDate = DateTime.Now;
                existing.UpdatedBy = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("UserId")?.Value ?? "0");  // Assuming you have a way to get the current user

                _ApplicationDbContext.SaveChanges();
                return existing;

            }
        }

        // ---------- READ (all) ----------
        public List<PlantMaster> GetAll()
        {

            return _ApplicationDbContext.PlantMaster
                           .OrderByDescending(p => p.PlantId)
                           .Where
                           (p => p.IsActive)
                           .ToList();

        }

        // ---------- READ (single) ----------
        public PlantMaster GetById(int plantId)
        {
            return _ApplicationDbContext.PlantMaster.Find(plantId);
        }


        // ---------- DELETE ----------
        public bool Delete(int plantId)
        {

            var existing = _ApplicationDbContext.PlantMaster.Find(plantId);
            if (existing == null)
                return false;
            existing.IsActive = false;
            _ApplicationDbContext.PlantMaster.Update(existing);
            _ApplicationDbContext.SaveChanges();
            return true;

        }
    }
}
