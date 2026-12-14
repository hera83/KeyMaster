using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Extensions;
using keymaster.Repositories.OutboxEvents.Dtos;
using keymaster.Repositories.OutboxEvents.Interfaces;
using keymaster.Repositories.OutboxEvents.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.OutboxEvents;

public class OutboxEventRepository(KeyMasterDbContext dbContext) : IOutboxEventRepository
{
    public async Task<bool> AddAsync(CreateOutboxEventDto dto, CancellationToken cancellationToken = default)
    {
        dbContext.OutboxEvents.Add(dto.ToEntity());
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<List<PendingOutboxEventDto>> GetPendingAsync(int max, CancellationToken cancellationToken = default)
    {
        var events = await dbContext.OutboxEvents.AsNoTracking()
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .Take(max)
            .Select(x => new PendingOutboxEventDto
            {
                Id = x.Id,
                Type = x.Type,
                IncidentId = x.IncidentId,
                ServiceId = x.ServiceId,
                RelatedId = x.RelatedId,
                DedupKey = x.DedupKey,
                OccurredAt = x.OccurredAt,
                Payload = x.Payload,
                IncidentNumber = x.Incident == null ? null : x.Incident.Number,
                IncidentStatus = x.Incident == null ? null : x.Incident.Status,
                IncidentOpenedAt = x.Incident == null ? null : x.Incident.OpenedAt,
                IncidentResolvedAt = x.Incident == null ? null : x.Incident.ResolvedAt,
                ServiceName = dbContext.Services.Where(s => s.Id == x.ServiceId).Select(s => s.Name).FirstOrDefault(),
                ServiceEnvironment = dbContext.Services.Where(s => s.Id == x.ServiceId).Select(s => (Data.Models.ServiceEnvironment?)s.Environment).FirstOrDefault(),
                ServiceOwnerEmail = dbContext.Services.Where(s => s.Id == x.ServiceId).Select(s => s.OwnerEmail).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var incidentIds = events.Where(x => x.IncidentId is not null).Select(x => x.IncidentId!.Value).Distinct().ToList();
        if (incidentIds.Count > 0)
        {
            var interfaces = await dbContext.IncidentEndpoints.AsNoTracking()
                .Where(x => incidentIds.Contains(x.IncidentId))
                .Select(x => new { x.IncidentId, x.Interface })
                .ToListAsync(cancellationToken);
            foreach (var item in events.Where(x => x.IncidentId is not null))
            {
                item.IncidentInterfaces = [.. interfaces.Where(x => x.IncidentId == item.IncidentId).Select(x => x.Interface).Distinct().Order()];
            }
        }

        return events;
    }

    public async Task<bool> MarkProcessedAsync(Guid id, DateTime processedAt, string note, CancellationToken cancellationToken = default) =>
        await dbContext.OutboxEvents
            .Where(x => x.Id == id && x.ProcessedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ProcessedAt, processedAt)
                .SetProperty(x => x.ProcessedNote, note.Truncate(OutboxEventConfiguration.NoteLength))
                .SetProperty(x => x.UpdatedAt, processedAt), cancellationToken) == 1;

    public Task<int> DeleteProcessedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default) =>
        dbContext.OutboxEvents
            .Where(x => x.ProcessedAt != null && x.ProcessedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
}
