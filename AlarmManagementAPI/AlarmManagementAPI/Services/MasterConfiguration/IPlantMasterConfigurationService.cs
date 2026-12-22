using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface IPlantMasterConfigurationService
    {
        PlantMaster Create(PlantDto plant);
        public List<PlantMaster> GetAll();

        PlantMaster GetById(int plantId);
        bool Delete(int plantId);
    }
}
