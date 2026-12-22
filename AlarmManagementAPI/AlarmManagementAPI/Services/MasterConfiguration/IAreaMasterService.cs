using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface IAreaMasterService
    {


        public AreaMaster CreateArea(AreaDto area);
        public List<AreaMaster> GetAllAreas();
        public List<AreaMaster> GetAreasByPlantId(int plantId);
        public AreaMaster GetAreaById(int areaId);
         public bool DeleteArea(int areaId);
    }
}
