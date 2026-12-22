namespace AlarmManagementAPI.Services.ETL;

using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.Collector;
using global::AlarmManagementAPI.Dtos;
using global::AlarmManagementAPI.Entity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public sealed class EtlConfigurationService
{
    private readonly ApplicationDbContext _db;
    //private readonly EtlDbContext _db;
    private readonly ICollectorConfigurationService _collectorconfiguration;
    public EtlConfigurationService(ApplicationDbContext db, ICollectorConfigurationService configurationService)
    {
        _db = db;
        _collectorconfiguration = configurationService;
    }

    public async Task<EtlConfigurationDto> SaveAsync(
    EtlConfigurationDto dto,
    string userId,
    CancellationToken ct = default)
    {
        if (dto.CollectorId == 0 ||
            dto.Mappings.Count == 0)
            throw new ArgumentException(
                "CollectorId, source table, and mappings are required.");

        var duplicateTargets = dto.Mappings
            .GroupBy(m => m.TargetColumn,
                StringComparer.OrdinalIgnoreCase)
            .Any(g => g.Count() > 1);

        if (duplicateTargets)
            throw new ArgumentException(
                "Each target column can only be mapped once.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        // One ETL configuration per collector:
        // reject if ANOTHER configuration already uses this CollectorId.
        // (x.Id != dto.Id lets an existing configuration be updated;
        //  for a new one dto.Id == 0, so any existing row blocks the insert.)
        bool collectorAlreadyUsed = await _db.EtlConfiguration
            .AsNoTracking()
            .AnyAsync(x => x.CollectorId == dto.CollectorId
                        && x.Id != dto.Id, ct);

        if (collectorAlreadyUsed)
            throw new InvalidOperationException(
                $"An ETL configuration already exists for CollectorId {dto.CollectorId}.");

        EtlConfiguration entity;
        int collectorNo=_collectorconfiguration.getCollectorNo(dto.CollectorId);
        if (dto.Id == 0)
        {
            entity = new EtlConfiguration();
            _db.EtlConfiguration.Add(entity);
        }
        else
        {
            entity = await _db.EtlConfiguration
                .SingleAsync(x => x.Id == dto.Id, ct);

            entity.CurrentVersion++;
        }

        entity.CollectorId = dto.CollectorId;
        entity.SourceSchema = "dbo";
        entity.SourceTable = "Collector" + "_Row_" + collectorNo;
        entity.TargetTable = "Collector" + "_" + collectorNo;
        entity.IncrementalLoad = dto.IncrementalLoad;
        entity.WatermarkColumn = dto.WatermarkColumn;
        entity.MappingsJson = JsonSerializer.Serialize(dto.Mappings);
        entity.IsActive = true;

        await _db.SaveChangesAsync(ct);

        var snapshot = new
        {
            entity.Id,
            entity.CollectorId,
            entity.SourceSchema,
            entity.SourceTable,
            entity.TargetTable,
            entity.IncrementalLoad,
            entity.WatermarkColumn,
            Mappings = dto.Mappings
        };

        _db.EtlConfigurationVersion.Add(
            new EtlConfigurationVersion
            {
                ConfigurationId = entity.Id,
                Version = entity.CurrentVersion,
                ConfigurationJson = JsonSerializer.Serialize(snapshot),
                CreatedBy = userId,
                CreatedAtUtc = DateTime.Now
            });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        dto.Id = entity.Id;
        return dto;
    }
    public async Task<EtlConfigurationDto?> GetAsync(
        int id, CancellationToken ct = default)
    {
        var entity = await _db.EtlConfiguration
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
            return null;
        string collectorName = await _db.CollectorConfiguration
            .Where(c => c.CollectorId == entity.CollectorId)
            .Select(c => c.CollectorName)
            .FirstOrDefaultAsync(ct) ?? string.Empty;
        return new EtlConfigurationDto
        {
            Id = entity.Id,
            CollectorId = entity.CollectorId,
            CollectorName = collectorName,
            //SourceSchema = entity.SourceSchema,
            //SourceTable = entity.SourceTable,
            //TargetTable = entity.TargetTable,
            IncrementalLoad = entity.IncrementalLoad,
            WatermarkColumn = entity.WatermarkColumn,
            Mappings = JsonSerializer.Deserialize<List<MappingDto>>(
                entity.MappingsJson) ?? []
        };
    }

    public async Task<List<CollectorConfigurationData>> getCollectorListForParsingAsync()
    {
        var collectors = await _db.CollectorConfiguration
    .AsNoTracking()
    .Where(c => !_db.EtlConfiguration
        .Any(e => e.CollectorId == c.CollectorId))
    .Select(c => new
    {
        c.CollectorId,
        c.CollectorName
    })
    .ToListAsync();

        return collectors.Select(c => new CollectorConfigurationData
        {
            CollectorId = c.CollectorId,
            CollectorName = c.CollectorName
        }).ToList();
    }
    public async Task<List<EtlConfigurationDto>> GetAllAsync(
    CancellationToken ct = default)
    {
        // One round trip: ETL config joined to its collector (left join, so a
        // missing collector still returns the config with an empty name).
        var rows = await (
            from e in _db.EtlConfiguration.AsNoTracking()
            join c in _db.CollectorConfiguration.AsNoTracking()
                on e.CollectorId equals c.CollectorId into collectors
            from c in collectors.DefaultIfEmpty()
            orderby e.Id
            select new
            {
                e.Id,
                e.CollectorId,
                CollectorName = c.CollectorName,
                e.IncrementalLoad,
                e.WatermarkColumn,
                e.MappingsJson
            })
            .ToListAsync(ct);

        return rows.Select(row => new EtlConfigurationDto
        {
            Id = row.Id,
            CollectorId = row.CollectorId,
            CollectorName = row.CollectorName ?? string.Empty,
            IncrementalLoad = row.IncrementalLoad,
            WatermarkColumn = row.WatermarkColumn,
            Mappings = string.IsNullOrWhiteSpace(row.MappingsJson)
                ? []
                : JsonSerializer.Deserialize<List<MappingDto>>(row.MappingsJson) ?? []
        }).ToList();
    }


    public async Task DeleteAsync(
    int id,
    string userId,
    CancellationToken ct = default)
    {
        if (id <= 0)
            throw new ArgumentException("A valid configuration Id is required.", nameof(id));

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var entity = await _db.EtlConfiguration
            .SingleOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
            throw new KeyNotFoundException(
                $"ETL configuration with Id {id} was not found.");

        if (!entity.IsActive)
            return; // already deactivated

        entity.IsActive = false;
        entity.CurrentVersion++;

        await _db.SaveChangesAsync(ct);

        // Record the deactivation in the version history
        var snapshot = new
        {
            entity.Id,
            entity.CollectorId,
            entity.SourceSchema,
            entity.SourceTable,
            entity.TargetTable,
            entity.IncrementalLoad,
            entity.WatermarkColumn,
            entity.IsActive,
            Mappings = JsonSerializer.Deserialize<object>(entity.MappingsJson)
        };

        _db.EtlConfigurationVersion.Add(
            new EtlConfigurationVersion
            {
                ConfigurationId = entity.Id,
                Version = entity.CurrentVersion,
                ConfigurationJson = JsonSerializer.Serialize(snapshot),
                CreatedBy = userId,
                CreatedAtUtc = DateTime.UtcNow
            });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
