using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using Microsoft.EntityFrameworkCore;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public class ShiftMasterService : IShiftMasterService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ShiftMasterService> _logger;

        public ShiftMasterService(
            ApplicationDbContext context,
            ILogger<ShiftMasterService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =====================================================
        // GET ALL
        // =====================================================

        public async Task<List<Shift>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Shift
                .OrderByDescending(x => x.ShiftId)
                .Select(x => new Shift
                {
                    ShiftId = x.ShiftId,
                    ShiftName = x.ShiftName,
                    StartTimeLocal = x.StartTimeLocal,
                    EndTimeLocal = x.EndTimeLocal,                      
                    IsActive = x.IsActive,
                    CreatedDate = x.CreatedDate,
                    UpdatedDate = x.UpdatedDate
                })
                .ToListAsync(cancellationToken);
        }

        // =====================================================
        // GET BY ID
        // =====================================================

        public async Task<Shift?> GetByIdAsync(
            int shiftId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Shift
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ShiftId == shiftId, cancellationToken);
        }

        // =====================================================
        // CREATE
        // =====================================================

        public async Task<Shift> CreateAsync(
            ShiftMasterDto dto,
            CancellationToken cancellationToken = default)
        {
            // Check duplicate shift name
            if (dto.ShiftId == 0)
            {
                var exists = await _context.Shift
                    .AnyAsync(
                        x => x.ShiftName == dto.ShiftName,
                        cancellationToken);

                if (exists)
                {
                    throw new InvalidOperationException(
                        $"Shift '{dto.ShiftName}' already exists.");
                }

                var shift = new Shift
                {
                    ShiftName = dto.ShiftName?.Trim(),
                    StartTimeLocal = dto.StartTimeLocal,
                    EndTimeLocal = dto.EndTimeLocal,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                _context.Shift.Add(shift);

                await _context.SaveChangesAsync(cancellationToken);

                return shift;
            }
            else
            {
                var shift = await _context.Shift
                .FirstOrDefaultAsync(
                    x => x.ShiftId == dto.ShiftId,
                    cancellationToken);

                if (shift == null)
                {
                    throw new InvalidOperationException(
                        $"Shift '{dto.ShiftName}'not  exists.");
                }

                // Check duplicate name
                var duplicate = await _context.Shift
                    .AnyAsync(
                        x => x.ShiftId != dto.ShiftId &&
                             x.ShiftName == dto.ShiftName,
                        cancellationToken);

                if (duplicate)
                {
                    throw new InvalidOperationException(
                        $"Shift '{dto.ShiftName}' already exists.");
                }

                shift.ShiftName = dto.ShiftName?.Trim();
                shift.StartTimeLocal = dto.StartTimeLocal;
                shift.EndTimeLocal = dto.EndTimeLocal;
                
                shift.IsActive =true;
                shift.UpdatedDate = DateTime.Now;

                await _context.SaveChangesAsync(cancellationToken);

                return shift;
            }
        }

        // =====================================================
        // UPDATE
        // =====================================================

        

        // =====================================================
        // DELETE
        // =====================================================

        public async Task<bool> DeleteAsync(
            int shiftId,
            CancellationToken cancellationToken = default)
        {
            var shift = await _context.Shift
                .FirstOrDefaultAsync(
                    x => x.ShiftId == shiftId,
                    cancellationToken);

            if (shift == null)
            {
                return false;
            }
            shift.IsActive = false;
            _context.Shift.Update(shift);

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
