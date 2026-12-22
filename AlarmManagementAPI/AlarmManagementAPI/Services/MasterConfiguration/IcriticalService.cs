using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Models;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface IcriticalService
    {
        List<TagMaster> GetAll();
        List<TagMasterDto> GetDtoAll();
        TagMaster GetById(int id);
        List<TagMaster> Create(TagMasterDto dto);
        List<TagMaster> Update(TagMasterDto dto);
        bool Delete(int id);

        List<TagMasterDto> GetTagByCollectorId(int collectorId);
        Task<List<CriticalAlarmDto>> CriticalAlarmData( int collectorId);
        Task<List<string>> GetTagList(string collectorName, int collectorId);
    }
}
