using AlarmManagementAPI.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Services.MasterConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ConsoleMasterController : ControllerBase
    {
        private readonly IConsoleMasterService _service;
        private readonly ILogger<ConsoleMasterController> _logger;

        public ConsoleMasterController(
            IConsoleMasterService service,
            ILogger<ConsoleMasterController> logger)
        {
            _service = service;
            _logger = logger;
        }

        // GET: api/ConsoleMaster
        [HttpGet("GetAllConsoles")]
        public IActionResult GetAll()
        {
            try
            {
                var result = _service.GetAllConsoles();

                return Ok(new
                {
                    success = true,
                    message = "Console list retrieved successfully.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting consoles.");

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // GET: api/ConsoleMaster/1
        [HttpGet("GetById")]
        public IActionResult GetById(int consoleId)
        {
            try
            {
                var result = _service.GetConsoleById(consoleId);

                if (result == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            $"Console with ID '{consoleId}' not found."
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
                _logger.LogError(ex,
                    "Error getting ConsoleId {ConsoleId}",
                    consoleId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // GET: api/ConsoleMaster/Area/1
        [HttpGet("GetByAreaId")]
        public IActionResult GetByAreaId(int areaId)
        {
            try
            {
                var result = _service.GetConsolesByAreaId(areaId);

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error getting consoles for AreaId {AreaId}",
                    areaId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // POST: api/ConsoleMaster
        [HttpPost("AddAndUpdateConsole")]
        public IActionResult Create([FromBody] ConsoleDto console)
        {
            try
            {
                if (console == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Console data is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(console.ConsoleName))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Console name is required."
                    });
                }

                console.ConsoleId = 0;

                var result = _service.CreateConsole(console);

                return Ok(new
                {
                    success = true,
                    message = "Console created successfully.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating console.");

                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // PUT: api/ConsoleMaster/1
        [HttpPut("{consoleId:int}")]
        public IActionResult Update(
            int consoleId,
            [FromBody] ConsoleDto console)
        {
            try
            {
                if (console == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Console data is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(console.ConsoleName))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Console name is required."
                    });
                }

                console.ConsoleId = consoleId;

                var result = _service.CreateConsole(console);

                return Ok(new
                {
                    success = true,
                    message = "Console updated successfully.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error updating ConsoleId {ConsoleId}",
                    consoleId);

                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // DELETE: api/ConsoleMaster/1
        [HttpDelete("DeleteConsole")]
        public IActionResult Delete(int consoleId)
        {
            try
            {
                var result = _service.DeleteConsole(consoleId);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            $"Console with ID '{consoleId}' not found."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Console deleted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error deleting ConsoleId {ConsoleId}",
                    consoleId);

                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}