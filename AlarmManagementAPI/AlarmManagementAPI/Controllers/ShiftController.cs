using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Services.MasterConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ShiftController : ControllerBase
    {
        private readonly IShiftMasterService _shiftService;
        private readonly ILogger<ShiftController> _logger;

        public ShiftController(
            IShiftMasterService shiftService,
            ILogger<ShiftController> logger)
        {
            _shiftService = shiftService;
            _logger = logger;
        }

        // GET: api/Shift/GetAllShifts
        [HttpGet("GetAllShifts")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
        {
            try
            {
                var shifts = await _shiftService.GetAllAsync(cancellationToken);

                return Ok(new
                {
                    success = true,
                    message = "Shift list retrieved successfully.",
                    data = shifts
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting shifts.");
                return StatusCode(500, new { success = false, message = "An error occurred while getting shifts." });
            }
        }

        // GET: api/Shift/GetById?shiftId=1
        [HttpGet("GetById")]
        public async Task<IActionResult> GetById(int shiftId, CancellationToken cancellationToken = default)
        {
            try
            {
                var shift = await _shiftService.GetByIdAsync(shiftId, cancellationToken);

                if (shift == null)
                {
                    return NotFound(new { success = false, message = $"Shift with ID '{shiftId}' not found." });
                }

                return Ok(new { success = true, message = "Shift retrieved successfully.", data = shift });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting shift with ID {ShiftId}.", shiftId);
                return StatusCode(500, new { success = false, message = "An error occurred while getting the shift." });
            }
        }

        // POST: api/Shift/AddShift
        [HttpPost("AddAndUpdateShift")]
        public async Task<IActionResult> Create([FromBody] ShiftMasterDto dto, CancellationToken cancellationToken = default)
        {
            try
            {
                if (dto == null)
                    return BadRequest(new { success = false, message = "Shift data is required." });

                var created = await _shiftService.CreateAsync(dto, cancellationToken);

                return Ok(new { success = true, message = "Shift created successfully.", data = created });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating shift.");
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

       

        // DELETE: api/Shift/DeleteShift?shiftId=1
        [HttpDelete("DeleteShift")]
        public async Task<IActionResult> Delete(int shiftId, CancellationToken cancellationToken = default)
        {
            try
            {
                var deleted = await _shiftService.DeleteAsync(shiftId, cancellationToken);

                if (!deleted)
                    return NotFound(new { success = false, message = $"Shift with ID '{shiftId}' not found." });

                return Ok(new { success = true, message = "Shift deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while deleting shift with ID {ShiftId}.", shiftId);
                return StatusCode(500, new { success = false, message = "An error occurred while deleting the shift." });
            }
        }
    }
}
