using keymaster.Data;
using keymaster.Repositories.AuditEntries.Dtos;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.Repositories.AuditEntries.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.AuditEntries;

public class AuditEntryRepository(KeyMasterDbContext dbContext, TimeProvider timeProvider) : IAuditEntryRepository
{
    public const int MaxPageSize = 200;

    public async Task<AuditEntryDto> AddAsync(CreateAuditEntryDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(timeProvider.GetUtcNow().UtcDateTime);
        dbContext.AuditEntries.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<AuditEntrySearchResultDto> SearchAsync(SearchAuditEntriesDto search, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxPageSize);

        var query = dbContext.AuditEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var pattern = "%" + EscapeLike(search.Text.Trim()) + "%";
            query = query.Where(x =>
                EF.Functions.Like(x.ActorName, pattern, "\\") ||
                EF.Functions.Like(x.TargetName ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.TargetId ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.ServiceName ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.Reason ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.Changes ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.CorrelationId ?? string.Empty, pattern, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(search.Action))
        {
            query = query.Where(x => x.Action == search.Action);
        }
        if (search.Result is not null)
        {
            query = query.Where(x => x.Result == search.Result);
        }
        if (search.ActorId is not null)
        {
            query = query.Where(x => x.ActorId == search.ActorId);
        }
        if (search.ServiceId is not null)
        {
            query = query.Where(x => x.ServiceId == search.ServiceId);
        }
        if (search.FromUtc is not null)
        {
            query = query.Where(x => x.OccurredAt >= search.FromUtc);
        }
        if (search.ToUtc is not null)
        {
            query = query.Where(x => x.OccurredAt < search.ToUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(AuditEntryMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

        return new AuditEntrySearchResultDto { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize };
    }

    public Task<AuditEntryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AuditEntries.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AuditEntryMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
