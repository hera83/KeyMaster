using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Repositories.McpToolTests.Interfaces;
using keymaster.Repositories.McpToolTests.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.McpToolTests;

/// <summary>Tilladelseslisten for MCP-tool-tests: de tools, en administrator har godkendt, og deres seneste resultat.</summary>
public class McpToolTestRepository(KeyMasterDbContext dbContext) : IMcpToolTestRepository
{
    public Task<List<McpToolTestDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.McpToolTests.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .OrderBy(x => x.ToolName)
            .Select(McpToolTestMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<McpToolTestDto?> GetAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default) =>
        dbContext.McpToolTests.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && x.ToolName == toolName)
            .Select(McpToolTestMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Dictionary<Guid, int>> CountEnabledAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        var ids = serviceIds.Distinct().ToList();
        var counts = await dbContext.McpToolTests.AsNoTracking()
            .Where(x => x.Enabled && ids.Contains(x.ServiceId))
            .GroupBy(x => x.ServiceId)
            .Select(x => new { ServiceId = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);
        return counts.ToDictionary(x => x.ServiceId, x => x.Count);
    }

    public async Task<McpToolTestDto> SaveAsync(SaveMcpToolTestDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.McpToolTests.FirstOrDefaultAsync(x => x.ServiceId == dto.ServiceId && x.ToolName == dto.ToolName, cancellationToken);
        if (entity is null)
        {
            entity = dto.ToEntity();
            dbContext.McpToolTests.Add(entity);
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default) =>
        await dbContext.McpToolTests.Where(x => x.ServiceId == serviceId && x.ToolName == toolName).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<bool> RecordRunAsync(Guid id, McpToolTestRunDto run, CancellationToken cancellationToken = default)
    {
        var message = run.Message is null ? null : McpToolTestMapper.Truncate(run.Message, McpToolTestConfiguration.MessageLength);
        return await dbContext.McpToolTests.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(t => t.LastRunAt, run.RunAt)
                .SetProperty(t => t.LastStatus, run.Status)
                .SetProperty(t => t.LastReason, run.Reason)
                .SetProperty(t => t.LastMessage, message)
                .SetProperty(t => t.LastDurationMs, run.DurationMs)
                .SetProperty(t => t.UpdatedAt, run.RunAt), cancellationToken) > 0;
    }
}
