using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.ReportAlarmKPI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static AlarmManagementAPI.Models.AlarmRateReport;
using AlarmManagementAPI.Services.AlarmKPI;
namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AlarmReportController : ControllerBase
    {
        private readonly IReportAlarmKPIService _reportService;
        private readonly IAlarmKpiService _alarmKpiService;
        public AlarmReportController(IReportAlarmKPIService reportService, IAlarmKpiService alarmKpiService)
        {
            _reportService = reportService;
            _alarmKpiService = alarmKpiService;
        }

        [HttpGet("GetPlantAreaConsole")]
        public async Task<IActionResult> GetHierarchy()
        {
            try
            {
                var result = await _reportService.GetPlantAreaConsoleAsync();

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error while fetching plant hierarchy.",
                    error = ex.Message
                });
            }
        }
        


        [HttpGet("top-bad-actors")]
        public async Task<ActionResult<IReadOnlyList<Dictionary<string, object?>>>> GetReport(

        [FromQuery] AlarmReportRequest request,
        CancellationToken ct = default)
        {

            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Request is required."
                });
            }

            var result = await _reportService.GetTopBadActorsAsync(request);
            return Ok(result);
        }

        [HttpGet("AlarmRateReport")]
        public async Task<ActionResult<AlarmRateReport>> Get(
            [FromQuery] AlarmReportRequest request)
        {
           
            try
            {
                var report = await _reportService.GetAlarmRatePerHourAsync(request);
                return Ok(report);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                // Replace with your logger (ILogger<AlarmRateController>) in a real project
                return StatusCode(500, $"An error occurred while generating the alarm rate report: {ex.Message}");
            }
        }

        [HttpGet("GetChatteringAlarmReport")]
        public async Task<ActionResult<ChatteringAlarmReport>> GetChatteringAlarmReport(
            [FromQuery] AlarmReportRequest request)
        {            

            try
            {
                var report = await _reportService.GetChatteringAlarmReportAsync(request);
                return Ok(report);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                // Replace with your logger (ILogger<ChatteringAlarmController>) in a real project
                return StatusCode(500, $"An error occurred while generating the chattering alarm report: {ex.Message}");
            }
        }



        [HttpGet("GetStadingAlarmReport")]
        public async Task<IActionResult> GetStaleAlarmReport(
       [FromQuery] AlarmReportRequest request,
       CancellationToken cancellationToken)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Request is required."
                    });
                }

                var result =
                    await _reportService.GetStaleAlarmReportAsync(
                        request,
                        cancellationToken);

                return Ok(new
                {
                    success = true,
                    message = "Stale alarm report generated successfully.",
                    data = result
                });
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
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        success = false,
                        message = "Error generating stale alarm report.",
                        error = ex.Message
                    });
            }
        }






        [HttpGet("GetFloodAlarmreport")]
        public async Task<IActionResult> GetAlarmFloodReport(
    [FromQuery] AlarmReportRequest request,
    CancellationToken ct)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Request is required."
                    });
                }

                var result =
                    await _reportService
                        .GetAlarmFloodReportAsync(request, ct);

                return Ok(new
                {
                    success = true,
                    message = "Alarm flood report retrieved successfully.",

                    hierarchyCount = result.Hierarchy.Count,
                    overallCount = result.Overall.Count,

                    hierarchy = result.Hierarchy,
                    overall = result.Overall
                });
            }
            catch (ArgumentException ex)
            {
                //_logger.LogWarning(
                //    ex,
                //    "Invalid alarm flood report request.");

                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                //_logger.LogError(
                //    ex,
                //    "Error while generating alarm flood report.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        success = false,
                        message =
                            "An error occurred while generating the alarm flood report."
                    });
            }
        }




        [HttpGet("PriorityReport")]
        public async Task<IActionResult> GetAlarmPriorityReport(
           [FromQuery] AlarmReportRequest request,
           CancellationToken ct)
        {
            try
            {
                var result =
                    await _reportService
                        .GetAlarmPriorityReportAsync(request, ct);

                return Ok(new
                {
                    success = true,
                    message = "Alarm priority report retrieved successfully.",
                    count = result.Count,
                    data = result
                });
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
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        success = false,
                        message = "An error occurred while generating the alarm priority report.",
                        error = ex.Message
                    });
            }
        }


        [HttpGet("AllTagReport")]
        public async Task<IActionResult> GetAlarmEvents(
       [FromQuery] AlarmReportRequest request,
       CancellationToken ct)
        {
            try
            {
                var result =
                    await _reportService.GetAlarmEventDetailsAsync(
                        request,
                        ct);

                return Ok(new
                {
                    success = true,
                    message = "Alarm event details retrieved successfully.",
                    count = result.Count,
                    data = result
                });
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
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }




        [HttpGet("GetAlarmKPIReport")]
        public async Task<IActionResult> GetAlarmKPI(
            [FromQuery] AlarmReportRequest request
            )
        {
            try
            {



                var result =
                    await _alarmKpiService.GetAlarmKPIAsync(
                       request.StartDate.Date,request.CollectionId,request.CollectionName);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Error while getting Alarm KPI.",
                        error = ex.Message
                    });
            }
        }
    }
}
