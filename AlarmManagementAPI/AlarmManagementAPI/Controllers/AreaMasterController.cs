using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Services.MasterConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AreaMasterController : ControllerBase
    {

        private readonly ILogger<AreaMasterController> _logger;
        private readonly IAreaMasterService _areamaster;
        public AreaMasterController(
            IAreaMasterService areamaster,
            ILogger<AreaMasterController> logger)
        {
            _areamaster = areamaster;
            _logger = logger;
        }

        // GET: api/AreaMaster
        [HttpGet("GetAllAreas")]
        public IActionResult GetAll()
        {
            try
            {
                var result = _areamaster.GetAllAreas();

                return Ok(new
                {
                    success = true,
                    message = "Area list retrieved successfully.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting areas.");

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // GET: api/AreaMaster/1
        [HttpGet("GetById")]
        public IActionResult GetById(int areaId)
        {
            try
            {
                var result = _areamaster.GetAreaById(areaId);

                if (result == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Area with ID '{areaId}' not found."
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting AreaId {AreaId}", areaId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // GET: api/AreaMaster/Plant/1
        [HttpGet("GetByPlantId")]
        public IActionResult GetByPlantId(int plantId)
        {
            try
            {
                var result = _areamaster.GetAreasByPlantId(plantId);

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error getting areas for PlantId {PlantId}",
                    plantId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // POST: api/AreaMaster
        [HttpPost("AddAndUpdate")]
        public IActionResult Create([FromBody] AreaDto area)
        {
            try
            {
                if (area == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Area data is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(area.AreaName))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Area name is required."
                    });
                }                

                var result = _areamaster.CreateArea(area);

                return Ok(new
                {
                    success = true,
                    message = "Area created successfully.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating area.");

                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

                // DELETE: api/AreaMaster/1
        [HttpDelete("DeleteArea")]
        public IActionResult Delete(int areaId)
        {
            try
            {
                var result = _areamaster.DeleteArea(areaId);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Area with ID '{areaId}' not found."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Area deleted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error deleting AreaId {AreaId}",
                    areaId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
