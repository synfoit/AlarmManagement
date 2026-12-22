using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface IShiftMasterService
    {
        Task<List<Shift>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Shift?> GetByIdAsync(
            int shiftId,
            CancellationToken cancellationToken = default);

        Task<Shift> CreateAsync(
            ShiftMasterDto dto,
            CancellationToken cancellationToken = default);

       

        Task<bool> DeleteAsync(
            int shiftId,
            CancellationToken cancellationToken = default);
    }
}
