using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface ISourceMappingService
    {
        List<SourceMapping> GetAllSourceMappings();
        List<SourceMapping> UpdateSourceMapping(SourceMappindAddDto sourceMapping);
        SourceMapping GetSourceMappingById(int sourceMappingId);
        List<SourceMappindAddDto> GetSourceMappindAddDtos();
        List<SourceMapping> CreateSourceMapping(SourceMappindAddDto sourceMapping);        
        bool DeleteSourceMapping(int consoleId);
    }
}
