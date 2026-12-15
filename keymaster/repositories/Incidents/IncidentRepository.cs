using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.Incidents.Interfaces;
using keymaster.Repositories.Incidents.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Incidents;

/// <summary>
/// Hændelser (Incidents) med endpoints (IncidentEndpoints), tidslinje (IncidentEvents) og outbox (OutboxEvents).
/// En ændring og dens outbox-hændelser skrives i én transaktion.
/// </summary>
public class IncidentRepository(KeyMasterDbContext dbContext) : IIncidentRepository
{
    /// <summary>Det første nummer er 1001 (vises som I-1001).</summary>
    public const int FirstNumber = 1001;

    public const int MaxPageSize = 200;

    public Task<List<IncidentDto>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        dbContext.Incidents.AsNoTracking()
            .Where(x => x.Status != IncidentStatus.Resolved)
            .OrderBy(x => x.Number)
            .Select(IncidentMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<HashSet<string>> GetUsedSourceRefsAsync(
        AlarmEventType eventType, IReadOnlyCollection<string> sourceRefs, CancellationToken cancellationToken = default)
    {
        if (sourceRefs.Count == 0)
        {
            return [];
        }

        var used = await dbContext.Incidents.AsNoTracking()
            .Where(x => x.EventType == eventType && x.SourceRef != null && sourceRefs.Contains(x.SourceRef))
            .Select(x => x.SourceRef!)
            .Distinct()
            .ToListAsync(cancellationToken);
        return [.. used];
    }

    public async Task<(SaveIncidentResult Result, IncidentDto? Incident)> SaveAsync(SaveIncidentDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        Incident? entity;
        if (dto.Id is { } id)
        {
            entity = await dbContext.Incidents.Include(x => x.Endpoints).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return (SaveIncidentResult.NotFound, null);
            }
        }
        else
        {
            var number = (await dbContext.Incidents.MaxAsync(x => (int?)x.Number, cancellationToken) ?? FirstNumber - 1) + 1;
            entity = new Incident { Number = number, Status = IncidentStatus.Open };
            dbContext.Incidents.Add(entity);
        }

        var existingEndpoints = entity.Endpoints.ToHashSet();
        dto.ApplyTo(entity);

        // Et nyt berørt endpoint på en eksisterende hændelse har allerede et Id fra EntityBase. Uden Add tror EF, at rækken
        // findes, og laver en UPDATE, der rammer 0 rækker (DbUpdateConcurrencyException), så hele evalueringen fejler.
        dbContext.IncidentEndpoints.AddRange(entity.Endpoints.Where(x => !existingEndpoints.Contains(x)).ToList());
        dbContext.IncidentEvents.AddRange(dto.NewEvents.Select(x => x.ToEntity(entity.Id)));
        dbContext.OutboxEvents.AddRange(dto.NewOutbox.Select(x => x.ToEntity(entity.Id, entity.ServiceId)));

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // En samtidig evaluering har oprettet hændelsen (eller outbox-hændelsen) først.
            await transaction.RollbackAsync(CancellationToken.None);
            dbContext.ChangeTracker.Clear();
            return (SaveIncidentResult.Duplicate, null);
        }

        await transaction.CommitAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();
        return (SaveIncidentResult.Saved, await GetByIdAsync(entity.Id, cancellationToken));
    }

    public async Task<IncidentSearchResultDto> SearchAsync(SearchIncidentsDto search, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxPageSize);
        var query = Visible(search.VisibleServiceIds, search.IncludeGlobal);

        if (search.Statuses is { Count: > 0 } statuses)
        {
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (search.EventType is { } eventType)
        {
            query = query.Where(x => x.EventType == eventType);
        }

        if (search.Environment is { } environment)
        {
            query = query.Where(x => x.Service != null && x.Service.Environment == environment);
        }

        if (search.ServiceId is { } serviceId)
        {
            query = query.Where(x => x.ServiceId == serviceId);
        }

        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var text = search.Text.Trim();
            var number = text.StartsWith("I-", StringComparison.OrdinalIgnoreCase) && int.TryParse(text[2..], out var n) ? n : (int?)null;
            query = query.Where(x => x.Number == number || EF.Functions.Like(x.Title, $"%{text}%") ||
                                     EF.Functions.Like(x.Summary, $"%{text}%") ||
                                     (x.Service != null && EF.Functions.Like(x.Service.Name, $"%{text}%")));
        }

        // Aktive først (de alvorligste øverst), derefter de nyeste.
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Status == IncidentStatus.Resolved ? 1 : 0)
            .ThenBy(x => x.Priority == AlarmPriority.Critical ? 0 : x.Priority == AlarmPriority.Warning ? 1 : 2)
            .ThenByDescending(x => x.OpenedAt)
            .ThenByDescending(x => x.Number)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(IncidentMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

        return new IncidentSearchResultDto { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<IncidentCountsDto> CountAsync(
        List<Guid>? visibleServiceIds, bool includeGlobal, DateTime resolvedSince, CancellationToken cancellationToken = default)
    {
        var counts = await Visible(visibleServiceIds, includeGlobal)
            .Where(x => x.Status != IncidentStatus.Resolved || x.ResolvedAt >= resolvedSince)
            .GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);

        return new IncidentCountsDto
        {
            Open = counts.FirstOrDefault(x => x.Status == IncidentStatus.Open)?.Count ?? 0,
            Acknowledged = counts.FirstOrDefault(x => x.Status == IncidentStatus.Acknowledged)?.Count ?? 0,
            Resolved = counts.FirstOrDefault(x => x.Status == IncidentStatus.Resolved)?.Count ?? 0
        };
    }

    public Task<IncidentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Incidents.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(IncidentMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IncidentDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var incident = await GetByIdAsync(id, cancellationToken);
        if (incident is null)
        {
            return null;
        }

        return new IncidentDetailsDto
        {
            Incident = incident,
            Events = await dbContext.IncidentEvents.AsNoTracking()
                .Where(x => x.IncidentId == id)
                .OrderBy(x => x.At).ThenBy(x => x.Id)
                .Select(IncidentMapper.ToEventDtoExpression)
                .ToListAsync(cancellationToken),
            Outbox = await dbContext.OutboxEvents.AsNoTracking()
                .Where(x => x.IncidentId == id)
                .OrderBy(x => x.OccurredAt)
                .Select(IncidentMapper.ToOutboxDtoExpression)
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<AcknowledgeIncidentResult> AcknowledgeAsync(Guid id, NewIncidentEventDto acknowledgement, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var actor = IncidentMapper.Truncate(acknowledgement.Actor, Data.Configurations.IncidentConfiguration.ActorLength);
        var updated = await dbContext.Incidents
            .Where(x => x.Id == id && x.Status == IncidentStatus.Open)
            .ExecuteUpdateAsync(x => x
                .SetProperty(i => i.Status, IncidentStatus.Acknowledged)
                .SetProperty(i => i.AcknowledgedAt, acknowledgement.At)
                .SetProperty(i => i.AcknowledgedBy, actor)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow), cancellationToken);
        if (updated == 0)
        {
            return await dbContext.Incidents.AnyAsync(x => x.Id == id, cancellationToken)
                ? AcknowledgeIncidentResult.NotOpen
                : AcknowledgeIncidentResult.NotFound;
        }

        dbContext.IncidentEvents.Add(acknowledgement.ToEntity(id));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AcknowledgeIncidentResult.Success;
    }

    public async Task<bool> AddCommentAsync(Guid id, NewIncidentEventDto comment, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Incidents.AnyAsync(x => x.Id == id, cancellationToken))
        {
            return false;
        }

        dbContext.IncidentEvents.Add(comment.ToEntity(id));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<Incident> Visible(List<Guid>? visibleServiceIds, bool includeGlobal)
    {
        var query = dbContext.Incidents.AsNoTracking();
        if (visibleServiceIds is not null)
        {
            query = query.Where(x => (x.ServiceId != null && visibleServiceIds.Contains(x.ServiceId.Value)) || (includeGlobal && x.ServiceId == null));
        }
        else if (!includeGlobal)
        {
            query = query.Where(x => x.ServiceId != null);
        }

        return query;
    }

    // Endpoints, tidslinje og outbox-hændelser slettes med (cascade i databasen).
    public async Task<int> DeleteResolvedBeforeAsync(DateTime cutoff, IReadOnlyCollection<string> keepSourceRefs, CancellationToken cancellationToken = default)
    {
        var highest = await dbContext.Incidents.MaxAsync(x => (int?)x.Number, cancellationToken);
        if (highest is null)
        {
            return 0;
        }

        var keep = keepSourceRefs.ToList();
        return await dbContext.Incidents
            .Where(x => x.Status == IncidentStatus.Resolved && x.ResolvedAt != null && x.ResolvedAt < cutoff && x.Number != highest &&
                        (x.SourceRef == null || !keep.Contains(x.SourceRef)) &&
                        !dbContext.OutboxEvents.Any(y => y.IncidentId == x.Id && y.ProcessedAt == null))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
