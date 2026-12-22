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
    public class PlantMasterController : ControllerBase
    {
        private readonly IPlantMasterConfigurationService _masterConfigurationService;
        private readonly ILogger<PlantMasterController> _logger;

        public PlantMasterController(
            IPlantMasterConfigurationService masterConfigurationService,
            ILogger<PlantMasterController> logger)
        {
            _masterConfigurationService = masterConfigurationService;
            _logger = logger;
        }

        // GET: api/PlantMaster
        [HttpGet("GetAllPlants")]
        public IActionResult GetAll()
        {
            try
            {
                var plants = _masterConfigurationService.GetAll();

                return Ok(new
                {
                    success = true,
                    message = "Plant list retrieved successfully.",
                    data = plants
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting plants.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting plants."
                });
            }
        }

        // GET: api/PlantMaster/1
        [HttpGet("GetById")]
        public IActionResult GetById(int plantId)
        {
            try
            {
                var plant = _masterConfigurationService.GetById(plantId);

                if (plant == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Plant with ID '{plantId}' not found."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Plant retrieved successfully.",
                    data = plant
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error while getting plant with ID {PlantId}.",
                    plantId);

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting the plant."
                });
            }
        }

        // POST: api/PlantMaster
        // Create new plant
        [HttpPost("AddAndUpdatePlant")]
        public IActionResult Create([FromBody] PlantDto plant)
        {
            try
            {
                if (plant == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Plant data is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(plant.PlantName))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Plant name is required."
                    });
                }


                var createdPlant = _masterConfigurationService.Create(plant);

                return Ok(new
                {
                    success = true,
                    message = "Plant created successfully.",
                    data = createdPlant
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating plant.");

                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }



        // DELETE: api/PlantMaster/1
        [HttpDelete("DeletePlant")]
        public IActionResult Delete(int plantId)
        {
            try
            {
                var result = _masterConfigurationService.Delete(plantId);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Plant with ID '{plantId}' not found."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Plant deleted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error while deleting plant with ID {PlantId}.",
                    plantId);

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while deleting the plant."
                });
            }
        }
    }

}

