using AlarmManagementAPI.DTOs;
using AlarmManagementAPI.Services.ETL;
using Microsoft.AspNetCore.Mvc;

namespace AlarmManagementAPI.Controllers;

[Route("api/etl/lookup-tables")]
[ApiController]
public class LookupController : ControllerBase
{
    private readonly ILookupService _service;

    public LookupController(ILookupService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);

        if (result == null)
            return NotFound("Lookup table not found.");

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(LookupCreateUpdateDto dto)
    {
        try
        {
            var id = await _service.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id },
                new { id, message = "Lookup table created successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        LookupCreateUpdateDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);

            if (!result)
                return NotFound("Lookup table not found.");

            return Ok(new { message = "Lookup table updated successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _service.DeleteAsync(id);

        if (!result)
            return NotFound("Lookup table not found.");

        return Ok(new { message = "Lookup table deactivated successfully." });
    }

    [HttpPost("{id:int}/details")]
    public async Task<IActionResult> AddDetail(
        int id,
        LookupDetailDto dto)
    {
        try
        {
            var detailId = await _service.AddDetailAsync(id, dto);

            return Ok(new { id = detailId, message = "Lookup detail added successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("details/{detailId:int}")]
    public async Task<IActionResult> UpdateDetail(
        int detailId,
        LookupDetailDto dto)
    {
        try
        {
            var result = await _service.UpdateDetailAsync(detailId, dto);

            if (!result)
                return NotFound("Lookup detail not found.");

            return Ok(new { message = "Lookup detail updated successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("details/{detailId:int}")]
    public async Task<IActionResult> DeleteDetail(int detailId)
    {
        var result = await _service.DeleteDetailAsync(detailId);

        if (!result)
            return NotFound("Lookup detail not found.");

        return Ok(new { message = "Lookup detail deleted successfully." });
    }
}