namespace AlarmManagementAPI.Services.ETL;
using AlarmManagementAPI.DTOs;

public interface ILookupService
{
    Task<List<LookupResponseDto>> GetAllAsync();

    Task<LookupResponseDto?> GetByIdAsync(int id);

    Task<int> CreateAsync(LookupCreateUpdateDto dto);

    Task<bool> UpdateAsync(int id, LookupCreateUpdateDto dto);

    Task<bool> DeleteAsync(int id);

    Task<int> AddDetailAsync(int lookupTableId, LookupDetailDto dto);

    Task<bool> UpdateDetailAsync(int detailId, LookupDetailDto dto);

    Task<bool> DeleteDetailAsync(int detailId);
}
