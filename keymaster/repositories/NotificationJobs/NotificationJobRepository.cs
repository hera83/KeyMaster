using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.NotificationJobs.Mappers;
using keymaster.Repositories.RemoteKeys.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.NotificationJobs;

/// <summary>
/// Mailkøen (NotificationJobs) og forsøgene (NotificationAttempts). En mail claimes med en betinget opdatering, så kun én
/// instans sender den ad gangen, og forsøg og ny tilstand gemmes i én transaktion.
/// </summary>
public class NotificationJobRepository(KeyMasterDbContext dbContext) : INotificationJobRepository
{
    public const int MaxPageSize = 200;

    /// <summary>Fejlkoden på påmindelser, der er annulleret, fordi nøglen er ændret.</summary>
    public const string SupersededErrorCode = "mail.superseded";

    public const string SupersededMessage =
        "Annulleret automatisk: nøglens udløb er ændret, nøglen er udløbet, eller nøglen kan ikke længere få påmindelser (fjernet, deaktiveret, tilbagekaldt eller servicen arkiveret).";

    public const string EarlierStepMessage =
        "Annulleret automatisk: et senere trin er nået, før påmindelsen blev sendt. Kun det aktuelle trin sendes.";

    public async Task<(NotificationJobChangeResult Result, NotificationJobDto? Job)> EnqueueAsync(CreateNotificationJobDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.NotificationJobs.Add(entity);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            dbContext.ChangeTracker.Clear();
            return (NotificationJobChangeResult.Duplicate, null);
        }

        return (NotificationJobChangeResult.Success, await GetByIdAsync(entity.Id, cancellationToken));
    }

    public async Task<List<ClaimedNotificationJobDto>> ClaimDueAsync(string owner, DateTime now, DateTime leaseUntil, int max, CancellationToken cancellationToken = default)
    {
        var candidates = await Claimable(dbContext.NotificationJobs.AsNoTracking(), now)
            .OrderBy(x => x.NextAttemptAt ?? x.DueAt)
            .Select(x => x.Id)
            .Take(max * 2)
            .ToListAsync(cancellationToken);

        List<Guid> claimed = [];
        foreach (var id in candidates)
        {
            if (claimed.Count >= max)
            {
                break;
            }

            // Betingelsen gentages i opdateringen, så en anden instans, der nåede først, vinder.
            var updated = await Claimable(dbContext.NotificationJobs.Where(x => x.Id == id), now)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(j => j.State, NotificationJobState.Sending)
                    .SetProperty(j => j.LeaseOwner, owner)
                    .SetProperty(j => j.LeaseUntil, leaseUntil)
                    .SetProperty(j => j.UpdatedAt, now), cancellationToken);
            if (updated == 1)
            {
                claimed.Add(id);
            }
        }

        if (claimed.Count == 0)
        {
            return [];
        }

        var jobs = await dbContext.NotificationJobs.AsNoTracking()
            .Where(x => claimed.Contains(x.Id) && x.LeaseOwner == owner)
            .Select(x => new ClaimedNotificationJobDto
            {
                Job = new NotificationJobDto
                {
                    Id = x.Id,
                    Source = x.Source,
                    TemplateType = x.TemplateType,
                    TemplateVersion = x.TemplateVersion,
                    Recipient = x.Recipient,
                    Subject = x.Subject,
                    ServiceId = x.ServiceId,
                    ServiceName = x.Service == null ? null : x.Service.Name,
                    ServiceEnvironment = x.Service == null ? null : x.Service.Environment,
                    RelatedId = x.RelatedId,
                    ExpiryRevision = x.ExpiryRevision,
                    DedupKey = x.DedupKey,
                    State = x.State,
                    DueAt = x.DueAt,
                    NextAttemptAt = x.NextAttemptAt,
                    Attempts = x.Attempts,
                    MaxAttempts = x.MaxAttempts,
                    LeaseOwner = x.LeaseOwner,
                    LeaseUntil = x.LeaseUntil,
                    ErrorCode = x.ErrorCode,
                    LastError = x.LastError,
                    MessageId = x.MessageId,
                    SentAt = x.SentAt,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                },
                TextBody = x.TextBody,
                HtmlBody = x.HtmlBody
            })
            .ToListAsync(cancellationToken);

        return jobs.OrderBy(x => claimed.IndexOf(x.Job.Id)).ToList();
    }

    public Task<NotificationJobDto?> GetClaimedAsync(Guid id, string owner, DateTime now, CancellationToken cancellationToken = default) =>
        dbContext.NotificationJobs.AsNoTracking()
            .Where(x => x.Id == id && x.State == NotificationJobState.Sending && x.LeaseOwner == owner && x.LeaseUntil > now)
            .Select(NotificationJobMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> CompleteAttemptAsync(CompleteNotificationAttemptDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var number = await dbContext.NotificationAttempts.Where(x => x.JobId == dto.JobId).MaxAsync(x => (int?)x.Number, cancellationToken) ?? 0;
        dbContext.NotificationAttempts.Add(dto.ToAttempt(number + 1));
        await dbContext.SaveChangesAsync(cancellationToken);

        var lastError = dto.Outcome == NotificationAttemptOutcome.Sent || dto.Message is null
            ? null
            : SecretRedactor.Redact(dto.Message).Truncate(NotificationJobConfiguration.ErrorLength);
        var errorCode = dto.Outcome == NotificationAttemptOutcome.Sent ? null : dto.ErrorCode;
        var updated = await dbContext.NotificationJobs
            .Where(x => x.Id == dto.JobId && x.State == NotificationJobState.Sending && x.LeaseOwner == dto.Owner)
            .ExecuteUpdateAsync(x => x
                .SetProperty(j => j.State, dto.NewState)
                .SetProperty(j => j.Attempts, j => j.Attempts + 1)
                .SetProperty(j => j.NextAttemptAt, dto.NextAttemptAt)
                .SetProperty(j => j.LeaseOwner, (string?)null)
                .SetProperty(j => j.LeaseUntil, (DateTime?)null)
                .SetProperty(j => j.ErrorCode, errorCode)
                .SetProperty(j => j.LastError, lastError)
                .SetProperty(j => j.MessageId, j => j.MessageId ?? dto.MessageId)
                .SetProperty(j => j.SentAt, j => dto.SentAt ?? j.SentAt)
                .SetProperty(j => j.UpdatedAt, dto.Now), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return updated == 1;
    }

    public Task<NotificationJobDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.NotificationJobs.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(NotificationJobMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<NotificationJobDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var job = await GetByIdAsync(id, cancellationToken);
        if (job is null)
        {
            return null;
        }

        var content = await dbContext.NotificationJobs.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.TextBody, x.HtmlBody })
            .FirstAsync(cancellationToken);

        var attempts = await dbContext.NotificationAttempts.AsNoTracking()
            .Where(x => x.JobId == id)
            .OrderByDescending(x => x.Number)
            .Select(NotificationJobMapper.ToAttemptDtoExpression)
            .ToListAsync(cancellationToken);

        return new NotificationJobDetailsDto { Job = job, TextBody = content.TextBody, HtmlBody = content.HtmlBody, Attempts = attempts };
    }

    public async Task<NotificationJobSearchResultDto> SearchAsync(SearchNotificationJobsDto search, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxPageSize);
        var query = Visible(search.VisibleServiceIds);

        if (search.States is { Count: > 0 } states)
        {
            query = query.Where(x => states.Contains(x.State));
        }

        if (search.ServiceId is { } serviceId)
        {
            query = query.Where(x => x.ServiceId == serviceId);
        }

        if (search.RelatedId is { } relatedId)
        {
            query = query.Where(x => x.RelatedId == relatedId);
        }

        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var pattern = $"%{search.Text.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.Recipient, pattern) || EF.Functions.Like(x.Subject, pattern) ||
                                     (x.Service != null && EF.Functions.Like(x.Service.Name, pattern)));
        }

        if (search.FromUtc is { } from)
        {
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (search.ToUtc is { } to)
        {
            query = query.Where(x => x.CreatedAt < to);
        }

        var total = await query.CountAsync(cancellationToken);
        var ordered = search.OrderByDue
            ? query.OrderBy(x => x.NextAttemptAt ?? x.DueAt).ThenBy(x => x.CreatedAt)
            : query.OrderByDescending(x => x.CreatedAt);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(NotificationJobMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

        return new NotificationJobSearchResultDto { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<Dictionary<NotificationJobState, int>> CountByStateAsync(List<Guid>? visibleServiceIds, CancellationToken cancellationToken = default) =>
        await Visible(visibleServiceIds)
            .GroupBy(x => x.State)
            .Select(x => new { State = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.State, x => x.Count, cancellationToken);

    public async Task<NotificationJobChangeResult> RetryAsync(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.NotificationJobs
            .Where(x => x.Id == id && (x.State == NotificationJobState.Retrying || x.State == NotificationJobState.DeadLetter || x.State == NotificationJobState.Failed))
            .ExecuteUpdateAsync(x => x
                .SetProperty(j => j.State, NotificationJobState.Scheduled)
                .SetProperty(j => j.Attempts, 0)
                .SetProperty(j => j.NextAttemptAt, now)
                .SetProperty(j => j.LeaseOwner, (string?)null)
                .SetProperty(j => j.LeaseUntil, (DateTime?)null)
                .SetProperty(j => j.UpdatedAt, now), cancellationToken);
        return updated == 1 ? NotificationJobChangeResult.Success : await MissingOrInvalidAsync(id, cancellationToken);
    }

    public async Task<NotificationJobChangeResult> CancelAsync(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.NotificationJobs
            .Where(x => x.Id == id && (x.State == NotificationJobState.Scheduled || x.State == NotificationJobState.Retrying || x.State == NotificationJobState.DeadLetter))
            .ExecuteUpdateAsync(x => x
                .SetProperty(j => j.State, NotificationJobState.Cancelled)
                .SetProperty(j => j.NextAttemptAt, (DateTime?)null)
                .SetProperty(j => j.UpdatedAt, now), cancellationToken);
        return updated == 1 ? NotificationJobChangeResult.Success : await MissingOrInvalidAsync(id, cancellationToken);
    }

    public async Task<HashSet<string>> GetExistingDedupKeysAsync(IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken = default)
    {
        if (dedupKeys.Count == 0)
        {
            return [];
        }

        var keys = dedupKeys.Distinct().ToList();
        var existing = await dbContext.NotificationJobs.AsNoTracking()
            .Where(x => x.DedupKey != null && keys.Contains(x.DedupKey))
            .Select(x => x.DedupKey!)
            .ToListAsync(cancellationToken);
        return existing.ToHashSet(StringComparer.Ordinal);
    }

    public Task<int> CancelStaleKeyRemindersAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        // Nøgler, der stadig kan få påmindelser. En påmindelse er forældet, når nøglen ikke er blandt dem med samme revision,
        // og en påmindelse før udløbet er forældet, når nøglen er udløbet (den må ikke sige "udløber om 7 dage" bagefter).
        var eligibleKeys = dbContext.RemoteKeys.Where(RemoteKeyMapper.CanGetRemindersExpression);
        return PendingKeyReminders(now)
            .Where(x => !eligibleKeys.Any(k => k.Id == x.RelatedId && k.ExpiryRevision == x.ExpiryRevision &&
                                               (x.TemplateType != EmailTemplateType.KeyExpiring || k.ExpiresAt > now)))
            .ExecuteUpdateAsync(x => x
                .SetProperty(j => j.State, NotificationJobState.Cancelled)
                .SetProperty(j => j.NextAttemptAt, (DateTime?)null)
                .SetProperty(j => j.LeaseOwner, (string?)null)
                .SetProperty(j => j.LeaseUntil, (DateTime?)null)
                .SetProperty(j => j.ErrorCode, SupersededErrorCode)
                .SetProperty(j => j.LastError, SupersededMessage)
                // DedupKey fjernes, så påmindelsen kan lægges i kø igen, hvis nøglen igen kan få påmindelser med samme revision.
                .SetProperty(j => j.DedupKey, (string?)null)
                .SetProperty(j => j.UpdatedAt, now), cancellationToken);
    }

    public Task<int> CancelEarlierKeyRemindersAsync(Guid keyId, int revision, string currentDedupKey, DateTime now, CancellationToken cancellationToken = default)
    {
        var prefix = currentDedupKey + ":";
        return PendingKeyReminders(now)
            .Where(x => x.RelatedId == keyId && x.ExpiryRevision == revision && x.DedupKey != null && !x.DedupKey.StartsWith(prefix))
            .ExecuteUpdateAsync(x => x
                .SetProperty(j => j.State, NotificationJobState.Cancelled)
                .SetProperty(j => j.NextAttemptAt, (DateTime?)null)
                .SetProperty(j => j.LeaseOwner, (string?)null)
                .SetProperty(j => j.LeaseUntil, (DateTime?)null)
                .SetProperty(j => j.ErrorCode, SupersededErrorCode)
                .SetProperty(j => j.LastError, EarlierStepMessage)
                // DedupKey beholdes: et tidligere trin bliver aldrig aktuelt igen for samme revision.
                .SetProperty(j => j.UpdatedAt, now), cancellationToken);
    }

    /// <summary>Påmindelser om udløb, der ikke er sendt: Planlagt, Genforsøg og Sender med udløbet lease.</summary>
    private IQueryable<NotificationJob> PendingKeyReminders(DateTime now) =>
        dbContext.NotificationJobs.Where(x => x.Source == NotificationSource.KeyExpiry &&
            (x.State == NotificationJobState.Scheduled || x.State == NotificationJobState.Retrying ||
             (x.State == NotificationJobState.Sending && x.LeaseUntil != null && x.LeaseUntil < now)));

    /// <summary>Mails, der må claimes nu: Planlagt og Genforsøg, der er forfaldne, og Sender med udløbet lease (en instans gik ned).</summary>
    private static IQueryable<NotificationJob> Claimable(IQueryable<NotificationJob> query, DateTime now) =>
        query.Where(x =>
            ((x.State == NotificationJobState.Scheduled || x.State == NotificationJobState.Retrying) && x.NextAttemptAt != null && x.NextAttemptAt <= now) ||
            (x.State == NotificationJobState.Sending && x.LeaseUntil != null && x.LeaseUntil < now));

    private IQueryable<NotificationJob> Visible(List<Guid>? visibleServiceIds)
    {
        var query = dbContext.NotificationJobs.AsNoTracking();
        return visibleServiceIds is null
            ? query
            : query.Where(x => x.ServiceId == null || visibleServiceIds.Contains(x.ServiceId.Value));
    }

    private async Task<NotificationJobChangeResult> MissingOrInvalidAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.NotificationJobs.AnyAsync(x => x.Id == id, cancellationToken)
            ? NotificationJobChangeResult.InvalidState
            : NotificationJobChangeResult.NotFound;

    // Forsøgene slettes med (cascade i databasen).
    public Task<int> DeleteFinishedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default) =>
        dbContext.NotificationJobs
            .Where(x => x.CreatedAt < cutoff &&
                        (x.State == NotificationJobState.Sent || x.State == NotificationJobState.Failed ||
                         x.State == NotificationJobState.DeadLetter || x.State == NotificationJobState.Cancelled))
            .ExecuteDeleteAsync(cancellationToken);
}
