using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using AlarmManagementAPI.Services.Automail;
using AlarmManagementAPI.Models;
namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportScheduleController : ControllerBase
    {
        private readonly IReportScheduleService
           _reportScheduleService;

        private readonly ILogger<ReportScheduleController>
            _logger;

        public ReportScheduleController(
            IReportScheduleService reportScheduleService,
            ILogger<ReportScheduleController> logger)
        {
            _reportScheduleService =
                reportScheduleService;

            _logger = logger;
        }

        [HttpPost("generate")]
        public async Task<IActionResult> Generate(
            [FromBody] AlarmAutoReportRequest request,
            CancellationToken ct)
        {
            try
            {
                var result =
                    await _reportScheduleService
                        .GenerateReportAsync(
                            request,
                            ct);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    ex+
                    "Failed to generate alarm report.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        success = false,
                        message =
                            "Failed to generate alarm report."
                    });
            }
        }
    }
}
