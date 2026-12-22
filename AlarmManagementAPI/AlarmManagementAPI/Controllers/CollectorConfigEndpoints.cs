using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;

namespace AlarmManagementAPI.Controllers;
public static class CollectorConfigurationEndpoints
{
    public static void MapCollectorConfigurationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/collector-configs").WithTags("CollectorConfiguration");

        group.MapGet("/", async (ICollectorConfigurationService service, bool includeInactive = false) =>
            Results.Ok(await service.GetAllAsync(includeInactive)));

        group.MapGet("/data", async (ICollectorConfigurationService service, bool includeInactive = false) =>
           Results.Ok(await service.GetAllDataAsync(includeInactive)));

        group.MapGet("/{id:int}", async (int id, ICollectorConfigurationService service) =>
        {
            var config = await service.GetByIdAsync(id);
            return config is null ? Results.NotFound() : Results.Ok(config);
        });

        group.MapPost("/", async (CollectorConfigurationCreateDto dto, ICollectorConfigurationService service) =>
        {
            try
            {
                var created = await service.CreateAsync(dto);
                return Results.Created($"/api/collector-configs/{created.CollectorId}", created);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapPut("/{id:int}", async (int id, CollectorConfigurationUpdateDto dto, ICollectorConfigurationService service) =>
        {
            try
            {
                var updated = await service.UpdateAsync(id, dto);
                return Results.Ok(updated);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Soft delete - deactivates but keeps history and dependent rows intact.
        group.MapDelete("/{id:int}", async (int id, ICollectorConfigurationService service) =>
        {
            try
            {
                await service.DeactivateAsync(id);

                return Results.Ok(new
                {
                    success = true,
                    message = "Collector configuration deactivated successfully."
                });
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound(new
                {
                    success = false,
                    message = "Collector configuration not found."
                });
            }
        });

        group.MapGet("/{id:int}/rowtable-columns", async (int id, ICollectorConfigurationService service) =>
        {
            try
            {
                var columns = await service.GetRowTableColumns(id);
                return Results.Ok(columns);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });
        group.MapGet("/{id:int}/test-connection", async (int id, ICollectorConfigurationService service) =>
        {
            var (success, message) = await service.TestConnectionAsync(id);
            if (success)
            {
                return Results.Ok(new { message });
            }
            else
            {
                return Results.BadRequest(new { error = message });
            }
        });
    
        group.MapGet("/{id:int}/select-statement", async (int id, ICollectorConfigurationService service) =>
        {
            try
            {
                var selectStatement = await service.SelectStatement(id);
                return Results.Ok(new { selectStatement });
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });


        group.MapGet("/archive-data-sql", async (
    int id,
    string collectorName,
    string selectquery,
    ICollectorConfigurationService service) =>  
        {
            try
            {
                await service.CopyDataToSqlDestination(id, collectorName, selectquery);

                return Results.Ok(new
                {
                    message = "Archive operation completed."
                });
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });




        group.MapGet("/unmatched-collectors", async (ICollectorConfigurationService service) =>
        {
            var unmatchedCollectors = await service.GetUnmatchedCollectorsAsync();
            return Results.Ok(unmatchedCollectors);
        });
    }
}

