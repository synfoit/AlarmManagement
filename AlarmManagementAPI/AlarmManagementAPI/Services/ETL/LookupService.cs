using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.DTOs;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Services.ETL;
using Microsoft.EntityFrameworkCore;

namespace AlarmManagementAPI.Services;

public class LookupService : ILookupService
{
    private readonly ApplicationDbContext _context;

    public LookupService(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET ALL LOOKUP TABLES
    public async Task<List<LookupResponseDto>> GetAllAsync()
    {
        return await _context.LookupTable
            .AsNoTracking()
            .OrderBy(x => x.LookupName)
            .Select(x => new LookupResponseDto
            {
                Id = x.Id,
                LookupName = x.LookupName,
                Description = x.Description,
                IsActive = x.IsActive,
                CreateDate = x.CreateDate,
                Details = x.Details.Select(d => new LookupDetailDto
                {
                    Id = d.Id,
                    SourceValue = d.SourceValue,
                    TargetValue = d.TargetValue,
                    DataType = d.DataType
                }).ToList()
            })
            .ToListAsync();
    }

    // GET LOOKUP BY ID
    public async Task<LookupResponseDto?> GetByIdAsync(int id)
    {
        var lookup = await _context.LookupTable
            .AsNoTracking()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lookup == null)
            return null;

        return new LookupResponseDto
        {
            Id = lookup.Id,
            LookupName = lookup.LookupName,
            Description = lookup.Description,
            IsActive = lookup.IsActive,
            CreateDate = lookup.CreateDate,
            Details = lookup.Details.Select(d => new LookupDetailDto
            {
                Id = d.Id,
                SourceValue = d.SourceValue,
                TargetValue = d.TargetValue,
                DataType = d.DataType
            }).ToList()
        };
    }

    // CREATE LOOKUP TABLE WITH DETAILS
    public async Task<int> CreateAsync(LookupCreateUpdateDto dto)
    {
        ValidateLookup(dto);

        var exists = await _context.LookupTable
            .AnyAsync(x => x.LookupName == dto.LookupName);

        if (exists)
            throw new InvalidOperationException("Lookup name already exists.");

        var lookup = new LookupTable
        {
            LookupName = dto.LookupName.Trim(),
            Description = dto.Description,
            IsActive = dto.IsActive,
            CreateDate = DateTime.Now,
            Details = dto.Details.Select(d => new LookupTableDetail
            {
                SourceValue = d.SourceValue.Trim(),
                TargetValue = d.TargetValue.Trim(),
                DataType = d.DataType
            }).ToList()
        };

        _context.LookupTable.Add(lookup);

        await _context.SaveChangesAsync();

        return lookup.Id;
    }

    // UPDATE LOOKUP TABLE AND ITS DETAILS
    public async Task<bool> UpdateAsync(int id, LookupCreateUpdateDto dto)
    {
        ValidateLookup(dto);

        var lookup = await _context.LookupTable
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lookup == null)
            return false;

        var duplicateName = await _context.LookupTable
            .AnyAsync(x => x.Id != id &&
                           x.LookupName == dto.LookupName);

        if (duplicateName)
            throw new InvalidOperationException("Lookup name already exists.");

        lookup.LookupName = dto.LookupName.Trim();
        lookup.Description = dto.Description;
        lookup.IsActive = dto.IsActive;

        // Delete old details
        _context.LookupTableDetail.RemoveRange(lookup.Details);

        // Add updated details
        lookup.Details = dto.Details.Select(d => new LookupTableDetail
        {
            LookupTableId = id,
            SourceValue = d.SourceValue.Trim(),
            TargetValue = d.TargetValue.Trim(),
            DataType = d.DataType
        }).ToList();

        await _context.SaveChangesAsync();

        return true;
    }

    // SOFT DELETE LOOKUP TABLE
    public async Task<bool> DeleteAsync(int id)
    {
        var lookup = await _context.LookupTable
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lookup == null)
            return false;

        lookup.IsActive = false;

        await _context.SaveChangesAsync();

        return true;
    }

    // ADD LOOKUP DETAIL
    public async Task<int> AddDetailAsync(
        int lookupTableId,
        LookupDetailDto dto)
    {
        var lookupExists = await _context.LookupTable
            .AnyAsync(x => x.Id == lookupTableId && x.IsActive);

        if (!lookupExists)
            throw new InvalidOperationException("Lookup table not found or inactive.");

        ValidateDetail(dto);

        var duplicate = await _context.LookupTableDetail
            .AnyAsync(x => x.LookupTableId == lookupTableId &&
                           x.SourceValue == dto.SourceValue);

        if (duplicate)
            throw new InvalidOperationException("Source value already exists.");

        var detail = new LookupTableDetail
        {
            LookupTableId = lookupTableId,
            SourceValue = dto.SourceValue.Trim(),
            TargetValue = dto.TargetValue.Trim(),
            DataType = dto.DataType.Trim(),
        };

        _context.LookupTableDetail.Add(detail);

        await _context.SaveChangesAsync();

        return detail.Id;
    }

    // UPDATE LOOKUP DETAIL
    public async Task<bool> UpdateDetailAsync(
        int detailId,
        LookupDetailDto dto)
    {
        ValidateDetail(dto);

        var detail = await _context.LookupTableDetail
            .FirstOrDefaultAsync(x => x.Id == detailId);

        if (detail == null)
            return false;

        var duplicate = await _context.LookupTableDetail
            .AnyAsync(x => x.Id != detailId &&
                           x.LookupTableId == detail.LookupTableId &&
                           x.SourceValue == dto.SourceValue);

        if (duplicate)
            throw new InvalidOperationException("Source value already exists.");

        detail.SourceValue = dto.SourceValue.Trim();
        detail.TargetValue = dto.TargetValue.Trim();
        detail.DataType = dto.DataType;

        await _context.SaveChangesAsync();

        return true;
    }

    // DELETE LOOKUP DETAIL
    public async Task<bool> DeleteDetailAsync(int detailId)
    {
        var detail = await _context.LookupTableDetail
            .FirstOrDefaultAsync(x => x.Id == detailId);

        if (detail == null)
            return false;

        _context.LookupTableDetail.Remove(detail);

        await _context.SaveChangesAsync();

        return true;
    }

    private static void ValidateLookup(LookupCreateUpdateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.LookupName))
            throw new ArgumentException("Lookup name is required.");

        if (dto.Details == null)
            throw new ArgumentException("Lookup details are required.");

        var duplicateValues = dto.Details
            .Where(x => !string.IsNullOrWhiteSpace(x.SourceValue))
            .GroupBy(x => x.SourceValue.Trim(), StringComparer.OrdinalIgnoreCase)
            .Any(g => g.Count() > 1);

        if (duplicateValues)
            throw new ArgumentException("Duplicate source values are not allowed.");

        foreach (var detail in dto.Details)
            ValidateDetail(detail);
    }

    private static void ValidateDetail(LookupDetailDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.SourceValue))
            throw new ArgumentException("Source value is required.");

        if (string.IsNullOrWhiteSpace(dto.TargetValue))
            throw new ArgumentException("Target value is required.");
    }
}