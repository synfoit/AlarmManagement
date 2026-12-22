namespace AlarmManagementAPI.Repository;

using AlarmManagementAPI.Models;



public interface ICollectorConfigurationRepository
{
    Task<int> CreateAsync(CollectorConfiguration config);
    Task<CollectorConfiguration?> GetByIdAsync(int collectorId);

    Task<IEnumerable<CollectorConfigurationData>> GetAllDataAsync(
      bool includeInactive = false);
    Task<IEnumerable<CollectorConfiguration>> GetAllAsync(bool includeInactive = false);
    Task<bool> UpdateAsync(CollectorConfiguration config);

    Task<bool> DeactivateAsync(int collectorId, DateTime updatedDateTime, int updatedBy);

    Task<bool> HardDeleteAsync(int collectorId);


    Task<bool> IsCollectorNoExistsAsync(int collectorNo);
}
