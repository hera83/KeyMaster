using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.MonitorChecks.Interfaces;
using keymaster.Repositories.MonitorChecks.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.MonitorChecks;

/// <summary>
/// Kontroller, målinger og aggregater. Lease og afslutning bruger ExecuteUpdate med ejeren i WHERE, så to instanser
/// aldrig kører eller gemmer den samme kontrol samtidig.
/// </summary>
public class MonitorCheckRepository(KeyMasterDbContext dbContext) : IMonitorCheckRepository
{
    public const int MaxResults = 500;

    public Task<List<Guid>> GetServiceIdsMissingChecksAsync(int kindCount, int limit, CancellationToken cancellationToken = default) =>
        dbContext.Services.AsNoTracking()
            .Where(s => dbContext.MonitorChecks.Count(c => c.ServiceId == s.Id) < kindCount)
            .OrderBy(s => s.Id)
            .Select(s => s.Id)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);

    public async Task<int> AddMissingAsync(IReadOnlyCollection<NewMonitorCheckDto> checks, CancellationToken cancellationToken = default)
    {
        if (checks.Count == 0)
        {
            return 0;
        }

        var serviceIds = checks.Select(x => x.ServiceId).Distinct().ToList();
        var existing = await dbContext.MonitorChecks.AsNoTracking()
            .Where(x => serviceIds.Contains(x.ServiceId))
            .Select(x => new { x.ServiceId, x.Kind })
            .ToListAsync(cancellationToken);
        var known = existing.Select(x => (x.ServiceId, x.Kind)).ToHashSet();
        var missing = checks.Where(x => known.Add((x.ServiceId, x.Kind))).Select(x => x.ToEntity()).ToList();
        if (missing.Count == 0)
        {
            return 0;
        }

        dbContext.MonitorChecks.AddRange(missing);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return missing.Count;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 787 })
        {
            // En anden instans oprettede dem samtidig (unikt indeks), eller servicen blev slettet (fremmednøgle). Næste tik prøver igen.
            dbContext.ChangeTracker.Clear();
            return 0;
        }
    }

    public Task<MonitorCheckDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MonitorChecks.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(MonitorCheckMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<MonitorCheckDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var checks = await dbContext.MonitorChecks.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .Select(MonitorCheckMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return checks.OrderBy(x => x.Kind).ToList();
    }

    public async Task<List<MonitorCheckDto>> GetByServicesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        var ids = serviceIds.Distinct().ToList();
        var checks = await dbContext.MonitorChecks.AsNoTracking()
            .Where(x => ids.Contains(x.ServiceId))
            .Select(MonitorCheckMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return checks.OrderBy(x => x.ServiceId).ThenBy(x => x.Kind).ToList();
    }

    public Task<List<Guid>> GetDueIdsAsync(DateTime now, int limit, CancellationToken cancellationToken = default) =>
        dbContext.MonitorChecks.AsNoTracking()
            .Where(x => x.Enabled && x.Service!.Status == ServiceStatus.Active && x.NextRunAt <= now &&
                        (x.LeaseExpiresAt == null || x.LeaseExpiresAt <= now))
            .OrderBy(x => x.NextRunAt)
            .Select(x => x.Id)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);

    public async Task<bool> TryClaimAsync(Guid id, string owner, DateTime now, DateTime leaseUntil, bool ignoreSchedule, CancellationToken cancellationToken = default) =>
        await dbContext.MonitorChecks
            .Where(x => x.Id == id && (x.LeaseExpiresAt == null || x.LeaseExpiresAt <= now) &&
                        (ignoreSchedule || (x.Enabled && x.NextRunAt <= now)))
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.LeaseOwner, owner)
                .SetProperty(c => c.LeaseExpiresAt, leaseUntil)
                .SetProperty(c => c.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> CompleteAsync(Guid id, string owner, CompleteMonitorCheckDto dto, CancellationToken cancellationToken = default)
    {
        var check = await dbContext.MonitorChecks.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.ServiceId, x.Kind })
            .FirstOrDefaultAsync(cancellationToken);
        if (check is null)
        {
            return false;
        }

        var message = MonitorCheckMapper.Truncate(dto.Message, MonitorCheckConfiguration.MessageLength);
        var isUp = dto.IsUp;
        var isDown = dto.IsDown;
        var record = dto.Record;
        var successAt = dto.StartedAt;
        var certificateNotAfter = dto.CertificateNotAfter;
        var updatedAt = DateTime.UtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var updated = await dbContext.MonitorChecks
            .Where(x => x.Id == id && x.LeaseOwner == owner)
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.LastRunAt, dto.StartedAt)
                .SetProperty(c => c.LastStatus, dto.Status)
                .SetProperty(c => c.LastReason, dto.Reason)
                .SetProperty(c => c.LastMessage, message)
                .SetProperty(c => c.LastHttpStatus, dto.HttpStatus)
                .SetProperty(c => c.LastDurationMs, record ? dto.DurationMs : null)
                .SetProperty(c => c.LastSuccessAt, c => isUp ? successAt : c.LastSuccessAt)
                .SetProperty(c => c.ConsecutiveFailures, c => isUp ? 0 : isDown ? c.ConsecutiveFailures + 1 : c.ConsecutiveFailures)
                .SetProperty(c => c.ConsecutiveSuccesses, c => isUp ? c.ConsecutiveSuccesses + 1 : isDown ? 0 : c.ConsecutiveSuccesses)
                .SetProperty(c => c.CertificateNotAfter, c => certificateNotAfter ?? c.CertificateNotAfter)
                .SetProperty(c => c.NextRunAt, dto.NextRunAt)
                .SetProperty(c => c.LeaseOwner, (string?)null)
                .SetProperty(c => c.LeaseExpiresAt, (DateTime?)null)
                .SetProperty(c => c.UpdatedAt, updatedAt), cancellationToken);
        if (updated == 0)
        {
            return false;
        }

        if (record)
        {
            dbContext.MonitorResults.Add(dto.ToResultEntity(id, check.ServiceId, check.Kind));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ReleaseAsync(Guid id, string owner, CancellationToken cancellationToken = default) =>
        await dbContext.MonitorChecks
            .Where(x => x.Id == id && x.LeaseOwner == owner)
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.LeaseOwner, (string?)null)
                .SetProperty(c => c.LeaseExpiresAt, (DateTime?)null), cancellationToken) > 0;

    public async Task<MonitorCheckDto?> UpdateSettingsAsync(Guid id, MonitorCheckSettingsDto dto, DateTime? nextRunAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MonitorChecks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Enabled = dto.Enabled;
        entity.IntervalSeconds = dto.IntervalSeconds;
        entity.TimeoutSeconds = dto.TimeoutSeconds;
        entity.ExpectedStatus = dto.ExpectedStatus;
        entity.DegradedThresholdMs = dto.DegradedThresholdMs;
        entity.Path = string.IsNullOrWhiteSpace(dto.Path) ? null : dto.Path.Trim();
        if (nextRunAt is not null)
        {
            entity.NextRunAt = nextRunAt.Value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<List<MonitorResultDto>> GetRecentResultsAsync(Guid serviceId, MonitorCheckKind? kind, int count, CancellationToken cancellationToken = default) =>
        dbContext.MonitorResults.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && (kind == null || x.Kind == kind))
            .OrderByDescending(x => x.StartedAt).ThenByDescending(x => x.Id)
            .Take(Math.Clamp(count, 1, MaxResults))
            .Select(MonitorCheckMapper.ToResultDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<DateTime?> GetEarliestResultAtAsync(CancellationToken cancellationToken = default) =>
        await dbContext.MonitorResults.AsNoTracking()
            .OrderBy(x => x.StartedAt)
            .Select(x => (DateTime?)x.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DateTime?> GetLatestAggregateStartAsync(MonitorPeriod period, CancellationToken cancellationToken = default) =>
        await dbContext.MonitorAggregates.AsNoTracking()
            .Where(x => x.Period == period)
            .OrderByDescending(x => x.PeriodStart)
            .Select(x => (DateTime?)x.PeriodStart)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<MonitorAggregateDto>> SummarizeHourAsync(DateTime hourStart, CancellationToken cancellationToken = default)
    {
        var to = hourStart.AddHours(1);
        var rows = await dbContext.MonitorResults.AsNoTracking()
            .Where(x => x.StartedAt >= hourStart && x.StartedAt < to)
            .GroupBy(x => new { x.CheckId, x.ServiceId, x.Kind })
            .Select(g => new
            {
                g.Key.CheckId,
                g.Key.ServiceId,
                g.Key.Kind,
                Total = g.Count(),
                Online = g.Count(r => r.Status == MonitorStatus.Online),
                Degraded = g.Count(r => r.Status == MonitorStatus.Degraded),
                Unknown = g.Count(r => r.Status == MonitorStatus.Unknown || r.Status == MonitorStatus.NotConfigured || r.Status == MonitorStatus.Paused),
                Timeouts = g.Count(r => r.Reason == MonitorReason.Timeout),
                SuccessSum = g.Sum(r => r.Status == MonitorStatus.Online || r.Status == MonitorStatus.Degraded ? r.DurationMs : 0),
                SuccessMax = g.Max(r => r.Status == MonitorStatus.Online || r.Status == MonitorStatus.Degraded ? r.DurationMs : 0)
            })
            .ToListAsync(cancellationToken);

        return rows.Select(x => new MonitorAggregateDto
        {
            CheckId = x.CheckId,
            ServiceId = x.ServiceId,
            Kind = x.Kind,
            Period = MonitorPeriod.Hour,
            PeriodStart = hourStart,
            Total = x.Total,
            Online = x.Online,
            Degraded = x.Degraded,
            Unknown = x.Unknown,
            Failed = x.Total - x.Online - x.Degraded - x.Unknown,
            Timeouts = x.Timeouts,
            SuccessDurationMsSum = x.SuccessSum,
            SuccessDurationMsMax = x.SuccessMax
        }).ToList();
    }

    public async Task<List<MonitorAggregateDto>> SummarizeDayAsync(DateTime dayStart, CancellationToken cancellationToken = default)
    {
        var to = dayStart.AddDays(1);
        var rows = await dbContext.MonitorAggregates.AsNoTracking()
            .Where(x => x.Period == MonitorPeriod.Hour && x.PeriodStart >= dayStart && x.PeriodStart < to)
            .GroupBy(x => new { x.CheckId, x.ServiceId, x.Kind })
            .Select(g => new MonitorAggregateDto
            {
                CheckId = g.Key.CheckId,
                ServiceId = g.Key.ServiceId,
                Kind = g.Key.Kind,
                Period = MonitorPeriod.Day,
                PeriodStart = dayStart,
                Total = g.Sum(r => r.Total),
                Online = g.Sum(r => r.Online),
                Degraded = g.Sum(r => r.Degraded),
                Failed = g.Sum(r => r.Failed),
                Unknown = g.Sum(r => r.Unknown),
                Timeouts = g.Sum(r => r.Timeouts),
                SuccessDurationMsSum = g.Sum(r => r.SuccessDurationMsSum),
                SuccessDurationMsMax = g.Max(r => r.SuccessDurationMsMax)
            })
            .ToListAsync(cancellationToken);
        return rows;
    }

    public async Task ReplaceAggregatesAsync(MonitorPeriod period, DateTime periodStart, IReadOnlyCollection<MonitorAggregateDto> aggregates, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.MonitorAggregates
            .Where(x => x.Period == period && x.PeriodStart == periodStart)
            .ExecuteDeleteAsync(cancellationToken);

        var checkIds = aggregates.Select(x => x.CheckId).Distinct().ToList();
        var existingChecks = await dbContext.MonitorChecks.AsNoTracking()
            .Where(x => checkIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var known = existingChecks.ToHashSet();

        // En kontrol, der er slettet sammen med sin service siden optællingen, springes over (fremmednøglen).
        dbContext.MonitorAggregates.AddRange(aggregates
            .Where(x => known.Contains(x.CheckId) && x.Period == period && x.PeriodStart == periodStart)
            .Select(x => x.ToEntity()));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();
    }

    public async Task<List<MonitorAggregateDto>> GetAggregatesAsync(IReadOnlyCollection<Guid> serviceIds, MonitorPeriod period, DateTime from, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        var ids = serviceIds.Distinct().ToList();
        return await dbContext.MonitorAggregates.AsNoTracking()
            .Where(x => ids.Contains(x.ServiceId) && x.Period == period && x.PeriodStart >= from)
            .OrderBy(x => x.PeriodStart)
            .Select(MonitorCheckMapper.ToAggregateDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<int> DeleteResultsBeforeAsync(DateTime before, CancellationToken cancellationToken = default) =>
        dbContext.MonitorResults.Where(x => x.StartedAt < before).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteAggregatesBeforeAsync(MonitorPeriod period, DateTime before, CancellationToken cancellationToken = default) =>
        dbContext.MonitorAggregates.Where(x => x.Period == period && x.PeriodStart < before).ExecuteDeleteAsync(cancellationToken);
}
