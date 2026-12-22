using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Repository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TargetFieldController : ControllerBase
    {
        private readonly ITargetFieldRepository _repo;

        public TargetFieldController(ITargetFieldRepository repo) => _repo = repo;

        // GET api/targetfield?isActive=true
        [HttpGet]
        public async Task<ActionResult<List<TargetField>>> GetAll([FromQuery] bool? isActive)
            => Ok(await _repo.GetAllAsync(isActive));

        // GET api/targetfield/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TargetField>> GetById(int id)
        {
            var item = await _repo.GetByIdAsync(id);
            return item is null ? NotFound() : Ok(item);
        }

        // POST api/targetfield
        [HttpPost]
        public async Task<ActionResult<TargetField>> Create([FromBody] TargetFieldSaveDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.TargetFieldName))
                return BadRequest("TargetFieldName is required.");

            int newId = await _repo.CreateAsync(dto);
            var created = await _repo.GetByIdAsync(newId);
            return CreatedAtAction(nameof(GetById), new { id = newId }, created);
        }

        // PUT api/targetfield/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TargetFieldSaveDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.TargetFieldName))
                return BadRequest("TargetFieldName is required.");

            return await _repo.UpdateAsync(id, dto) ? NoContent() : NotFound();
        }

        // DELETE api/targetfield/5            -> soft delete (IsActive = 0)
        // DELETE api/targetfield/5?hard=true  -> physical delete
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, [FromQuery] bool hard = false, [FromQuery] string? user = null)
        {
            bool ok = hard ? await _repo.DeleteAsync(id) : await _repo.SoftDeleteAsync(id, user);
            return ok ? NoContent() : NotFound();
        }
    
}
}
