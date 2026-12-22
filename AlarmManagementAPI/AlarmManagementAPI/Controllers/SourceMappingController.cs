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
    public class SourceMappingController : ControllerBase
    {
        private readonly ISourceMappingService _sourceMappingService;

        private readonly ILogger<SourceMappingController> _logger;
        public SourceMappingController(ISourceMappingService sourceMappingService, ILogger<SourceMappingController> logger)
        {
            _sourceMappingService = sourceMappingService;
            _logger = logger;
        }

        [HttpGet("GetAllSourceMappings")]
        public IActionResult GetAllSourceMappings()
        {
            try
            {
                var sourceMappings = _sourceMappingService.GetSourceMappindAddDtos();
                return Ok(new
                {
                    success = true,
                    message = "Source mappings retrieved successfully.",
                    data = sourceMappings
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting source mappings.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting source mappings."
                });
            }
        }

        [HttpGet("GetSourceMappingById")]
        public IActionResult GetSourceMappingById(int sourceMappingId)
        {
            try
            {
                var sourceMapping = _sourceMappingService.GetSourceMappingById(sourceMappingId);
                if (sourceMapping == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Source mapping not found."
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "Source mapping retrieved successfully.",
                    data = sourceMapping
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting source mapping by ID.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting source mapping by ID."
                });
            }
        }

        [HttpPost("CreateSourceMapping")]
        public IActionResult CreateSourceMapping([FromBody] SourceMappindAddDto sourceMapping)
        {
            try
            {
                var createdSourceMapping = _sourceMappingService.CreateSourceMapping(sourceMapping);
                return Ok(new
                {
                    success = true,
                    message = "Source mapping created successfully.",
                    data = createdSourceMapping
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating source mapping.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while creating source mapping."
                });
            }
        }
        [HttpPut("UpdateSourceMapping")]
        public IActionResult UpdateSourceMapping([FromBody] SourceMappindAddDto sourceMapping)
        {
            try
            {
                var updatedSourceMapping = _sourceMappingService.UpdateSourceMapping(sourceMapping);
                if (updatedSourceMapping == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Source mapping not found."
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "Source mapping updated successfully.",
                    data = updatedSourceMapping
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while updating source mapping.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while updating source mapping."
                });
            }
        }
        [HttpDelete("DeleteSourceMapping")]
        public IActionResult DeleteSourceMapping(int sourceMappingId)
        {
            try
            {
                var deleted = _sourceMappingService.DeleteSourceMapping(sourceMappingId);
                if (!deleted)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Source mapping not found."
                    });
                }
                return Ok(new
                {
                    success = true,
                    message = "Source mapping deleted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while deleting source mapping.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while deleting source mapping."
                });
            }
        }
        
        }
    }

