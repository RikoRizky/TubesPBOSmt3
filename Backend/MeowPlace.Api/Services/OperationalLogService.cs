using Microsoft.EntityFrameworkCore;
using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Entities;

namespace MeowPlace.Api.Services;

public interface IOperationalLogService
{
    Task RecordAsync(
        string activityType,
        string category,
        string referenceId,
        string actor,
        string description,
        int? quantityDelta = null,
        decimal? amount = null);

    Task<IEnumerable<OperationalLogDto>> GetLogsAsync(string? category = null, int limit = 100);
}

public class OperationalLogService : IOperationalLogService
{
    private readonly MeowPlaceDbContext _context;

    public OperationalLogService(MeowPlaceDbContext context)
    {
        _context = context;
    }

    public async Task RecordAsync(
        string activityType,
        string category,
        string referenceId,
        string actor,
        string description,
        int? quantityDelta = null,
        decimal? amount = null)
    {
        var log = new OperationalLog
        {
            ActivityType = activityType,
            Category = category,
            ReferenceId = referenceId,
            Actor = string.IsNullOrWhiteSpace(actor) ? "Sistem" : actor,
            Description = description,
            QuantityDelta = quantityDelta,
            Amount = amount,
            CreatedAt = DateTime.UtcNow
        };

        _context.OperationalLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<OperationalLogDto>> GetLogsAsync(string? category = null, int limit = 100)
    {
        var query = _context.OperationalLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(l => l.Category == category);
        }

        var logs = await query
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Take(limit)
            .ToListAsync();

        return logs.Select(l => new OperationalLogDto
        {
            Id = l.Id,
            ActivityType = l.ActivityType,
            Category = l.Category,
            ReferenceId = l.ReferenceId,
            Actor = l.Actor,
            Description = l.Description,
            QuantityDelta = l.QuantityDelta,
            Amount = l.Amount,
            CreatedAt = l.CreatedAt
        });
    }
}
