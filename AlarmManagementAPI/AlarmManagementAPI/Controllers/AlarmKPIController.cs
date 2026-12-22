using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.AlarmKPI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AlarmKPIController : ControllerBase
    {

        private readonly IAlarmKpiService _alarmKpiService;
        private readonly IAlarmService _alarmService;
        public AlarmKPIController(
            IAlarmKpiService alarmKpiService, IAlarmService alarmService)
        {
            _alarmKpiService = alarmKpiService;
            _alarmService = alarmService;
        }


       

        [HttpGet("GetAlarmKPI")]
        public async Task<IActionResult> GetAlarmKPI(
            [FromQuery] DateTime selectedDate, [FromQuery] int CollectorId , [FromQuery] string CollectorName
            )
        {
            try
            {

               

                var result =
                    await _alarmKpiService.GetAlarmKPIAsync(
                       selectedDate.Date, CollectorId, CollectorName);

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
        [HttpGet("RationalizationDashboard")]
        public async Task<IActionResult> GetDashboard(
             [FromQuery] string DurationType, [FromQuery] DateTime? StartDate, [FromQuery] DateTime? EndDate, [FromQuery] int CollectorId, [FromQuery] string CollectorName)
        {
            try
            {



                var result =
                    await _alarmKpiService
                        .GetDashboardAsync(DurationType, StartDate, EndDate, CollectorId, CollectorName);


                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(
                    new
                    {
                        message = ex.Message
                    });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    new
                    {
                        message =
                            "Error while loading Alarm Rationalization Dashboard.",

                        error = ex.Message
                    });
            }
        }


        [HttpGet("ShiftWiseAlarmSummary")]
        public async Task<IActionResult> GetShiftWiseAlarmSummary(
            [FromQuery] DateTime SelectedDate, [FromQuery] int CollectorId, [FromQuery] string CollectorName)
        {
            try
            {
                var result =
                    await _alarmKpiService
                        .GetShiftWiseAlarmSummaryASC(SelectedDate, CollectorId, CollectorName);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(
                    new
                    {
                        message = ex.Message
                    });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    new
                    {
                        message =
                            "Error while loading Shift Wise Alarm Summary.",
                        error = ex.Message
                    });
            }
        }


        [HttpGet("LiveAlarms")]
        public async Task<ActionResult<IReadOnlyList<AlarmEvent>>> GetAlarms(
        [FromQuery] AlarmQuery query, CancellationToken ct)
        {
            var alarms = await _alarmService.GetAlarmsAsync(query, ct);
            return Ok(alarms);
        }

        //// GET /api/alarms/summary
        //[HttpGet("LiveAlarmsummary")]
        //public async Task<ActionResult<AlarmSummary>> GetSummary(CancellationToken ct)
        //{
        //    var summary = await _alarmKpiService.GetSummaryAsync(ct);
        //    return Ok(summary);
        //}
    }
}
