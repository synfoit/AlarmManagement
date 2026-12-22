using AlarmManagementAPI.Services.ETL;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EtlExecutionController : ControllerBase
    {
        private readonly EtlExecutionService _service;

        public EtlExecutionController(EtlExecutionService service)
        {
            _service = service;
        }

        [HttpPost("{configurationId:int}/run")]
        public async Task<IActionResult> Run(
            int configurationId,
            CancellationToken ct)
        {
            try
            {
                await _service.ExecuteAsync(configurationId, ct);

                return Ok(new
                {
                    Success = true,
                    Message = "ETL execution completed successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }
    }
}
