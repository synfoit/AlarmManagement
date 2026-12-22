using AlarmManagementAPI.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using AlarmManagementAPI.Services.MasterConfiguration;
using System.Threading.Tasks;
namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CriticalTagController : ControllerBase
    {

        public readonly IcriticalService _service;

        public CriticalTagController(IcriticalService service)
        {
            _service = service;
        }

        //[HttpGet("GetAllData")]
        //public IActionResult GetAll() => Ok(_service.GetAll());

        [HttpGet("GetAllDtoData")]
        public IActionResult GetAllDto() => Ok(_service.GetDtoAll());

        //[HttpGet("{id}")]
        //public IActionResult GetById(int id)
        //{
        //    var tag = _service.GetById(id);
        //    return tag == null ? NotFound() : Ok(tag);
        //}

        [HttpPost]
        public IActionResult Create([FromBody] TagMasterDto dto)
        {
            if (dto.CollectorId == 0)
                return BadRequest("CollectorId is required.");

            try
            {
                var created = _service.Create(dto);
                return Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpPut]
        public IActionResult Update([FromBody] TagMasterDto dto)
        {
            if (dto.CollectorId == 0)
                return BadRequest("CollectorId is required.");

            try
            {
                var updated = _service.Update(dto);
                return updated == null ? NotFound() : Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            return _service.Delete(id) ? Ok("Deleted") : NotFound();
        }

        [HttpGet("CollectorTagName")]
        public async Task<IActionResult> GetCollectorTagNameList(string collectorname, int collectorId)
        {
            try
            {
                var tagList = await _service.GetTagList(collectorname, collectorId);
                return Ok(tagList);
            }
            catch (Exception e)
            {
                return Conflict(e.Message);
            }

        }

        [HttpGet("GetDataFromCollectorId")]
        public IActionResult GetDataFromCollectorId(int collectorId)
        {
            try
            {
                var data = _service.GetTagByCollectorId(collectorId);
                return Ok(data);
            }
            catch (Exception e)
            {
                return Conflict(e.Message);
            }
        }


        [HttpGet("CriticalAlarmData")]
        public async Task<IActionResult> CriticalAlarmData(int collectorId)
        {
            var result = await _service.CriticalAlarmData(collectorId);

            return Ok(result);
        }



    }
}
