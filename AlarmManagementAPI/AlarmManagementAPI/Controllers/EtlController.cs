namespace AlarmManagementAPI.Controllers;
using global::AlarmManagementAPI.Dtos;
using global::AlarmManagementAPI.Services.ETL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


[ApiController]
[Route("api/etl")]
[Authorize]
public sealed class EtlController : ControllerBase
{
    private readonly ISourceReader _reader;
    private readonly EtlConfigurationService _configService;
    private readonly EtlPreviewService _previewService;

    public EtlController(
        ISourceReader reader,
        EtlConfigurationService configService,
        EtlPreviewService previewService)
    {
        _reader = reader;
        _configService = configService;
        _previewService = previewService;
    }

    [HttpPost("schema")]
    public async Task<IActionResult> GetSchema(
        [FromBody] SourceSchemaRequest request,
        CancellationToken ct)
    {
        var columns = await _reader.GetSchemaAsync(
            request.CollectorId,
            //request.Schema,
            request.Table,
            ct);

        return Ok(columns);
    }

    [HttpPost("configurations")]
    public async Task<IActionResult> SaveConfiguration(
        [FromBody] EtlConfigurationDto request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var saved = await _configService.SaveAsync(
            request, userId, ct);

        return Ok(saved);
    }

    [HttpGet("getConfigurationById/{id:int}")]
    public async Task<IActionResult> GetConfigurationById(
        int id, CancellationToken ct)
    {
        var config = await _configService.GetAsync(id, ct);

        return config is null ? NotFound() : Ok(config);
    }

    [HttpGet("getConfigurations")]
    public async Task<IActionResult> GetConfigurations(
       CancellationToken ct)
    {
        var config = await _configService.GetAllAsync(ct);

        return config is null ? NotFound() : Ok(config);
    }





    [HttpPost("preview")]
    public async Task<IActionResult> Preview(
        [FromBody] PreviewRequest request,
        CancellationToken ct)
    {
        var config = await _configService.GetAsync(
            request.ConfigurationId, ct);

        if (config is null)
            return NotFound("ETL configuration not found.");

        var preview = await _previewService.PreviewAsync(
            config, request.SampleSize, ct);

        return Ok(preview);
    }


    [HttpDelete]
    [Route("deleteConfiguration/{id:int}")]
    public async Task<IActionResult> DeleteConfiguration(
        int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        await _configService.DeleteAsync(id, userId, ct);
        return Ok();
    }

    [HttpGet]
    [Route("getCollectorListForParsing")]
    public async Task<IActionResult> getCollectorListForParsing(
         )
    {
        var config = await _configService.getCollectorListForParsingAsync();

        return config is null ? NotFound() : Ok(config);
    }
}