using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.Services.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Services;

public class ServiceRepository(KeyMasterDbContext dbContext, TimeProvider timeProvider) : IServiceRepository
{
    public const int MaxPageSize = 200;

    public async Task<ServiceSearchResultDto> SearchAsync(SearchServicesDto search, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxPageSize);

        var query = Visible(search.Access);
        query = search.Status is { } status
            ? query.Where(x => x.Status == status)
            : query.Where(x => x.Status != ServiceStatus.Archived);
        if (search.Environment is { } environment)
        {
            query = query.Where(x => x.Environment == environment);
        }
        if (!string.IsNullOrWhiteSpace(search.Group))
        {
            var group = search.Group.Trim();
            query = query.Where(x => x.Group == group);
        }
        if (!string.IsNullOrWhiteSpace(search.Owner))
        {
            var owner = search.Owner.Trim();
            query = query.Where(x => x.OwnerName == owner);
        }
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var pattern = "%" + EscapeLike(search.Text.Trim()) + "%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, pattern, "\\") ||
                EF.Functions.Like(x.Description ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.Group ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.OwnerName ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.OwnerEmail ?? string.Empty, pattern, "\\") ||
                x.Endpoints.Any(e => EF.Functions.Like(e.Url, pattern, "\\")));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Name).ThenBy(x => x.Environment)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ServiceMapper.ToListItemExpression)
            .ToListAsync(cancellationToken);

        return new ServiceSearchResultDto { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize };
    }

    public async Task<ServiceFilterOptionsDto> GetFilterOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        var query = Visible(access);
        var groups = await query.Where(x => x.Group != null).Select(x => x.Group!).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);
        var owners = await query.Where(x => x.OwnerName != null).Select(x => x.OwnerName!).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);
        return new ServiceFilterOptionsDto { Groups = groups, Owners = owners };
    }

    public Task<ServiceDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Services.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ServiceMapper.ToDtoExpression)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<ServiceSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        dbContext.Services.AsNoTracking()
            .OrderBy(x => x.Environment).ThenBy(x => x.Name)
            .Select(ServiceMapper.ToSummaryExpression)
            .ToListAsync(cancellationToken);

    public async Task<List<ServiceDto>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var distinct = ids.Distinct().ToList();
        return await dbContext.Services.AsNoTracking()
            .Where(x => distinct.Contains(x.Id))
            .OrderBy(x => x.Name).ThenBy(x => x.Environment)
            .Select(ServiceMapper.ToDtoExpression)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public Task<List<Guid>> GetVisibleIdsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default) =>
        Visible(access)
            .Where(x => x.Status != ServiceStatus.Archived)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<(SaveServiceResult Result, ServiceDto? Service)> CreateAsync(CreateServiceDto dto, CancellationToken cancellationToken = default)
    {
        // Kontrol og indsættelse i én transaktion (BEGIN IMMEDIATE), så to samtidige registreringer ikke giver dubletter.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = dto.ToEntity();
        var duplicate = await FindDuplicateAsync(null, entity.Name, entity.Environment, dto.KeyControllerUrl, cancellationToken);
        if (duplicate is not null)
        {
            return (duplicate.Value, null);
        }

        dbContext.Services.Add(entity);
        var result = await SaveAsync(entity, cancellationToken);
        if (result != SaveServiceResult.Success)
        {
            return (result, null);
        }

        await transaction.CommitAsync(cancellationToken);
        return (SaveServiceResult.Success, entity.ToDto());
    }

    public async Task<(SaveServiceResult Result, ServiceDto? Service)> UpdateAsync(
        Guid id, SaveServiceDto dto, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = await LoadAsync(id, cancellationToken);
        if (entity is null)
        {
            return (SaveServiceResult.NotFound, null);
        }
        if (entity.Status == ServiceStatus.Archived)
        {
            return (SaveServiceResult.InvalidStatus, null);
        }
        if (entity.ConcurrencyStamp != expectedStamp)
        {
            return (SaveServiceResult.ConcurrencyConflict, null);
        }

        var duplicate = await FindDuplicateAsync(id, dto.Name.Trim(), dto.Environment, dto.KeyControllerUrl, cancellationToken);
        if (duplicate is not null)
        {
            return (duplicate.Value, null);
        }

        var existingEndpoints = entity.Endpoints.ToHashSet();
        dto.ApplyTo(entity);

        // Et nyt endpoint (fx en MCP-URL, der var tom) har allerede et Id fra EntityBase. Uden Add tror EF, at rækken findes,
        // og laver en UPDATE, der rammer 0 rækker og bliver til ConcurrencyConflict.
        dbContext.ServiceEndpoints.AddRange(entity.Endpoints.Where(x => !existingEndpoints.Contains(x)).ToList());

        var result = await SaveWithResultAsync(entity, cancellationToken);
        if (result.Result == SaveServiceResult.Success)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public async Task<(SaveServiceResult Result, ServiceDto? Service)> ArchiveAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        var entity = await LoadAsync(id, cancellationToken);
        if (entity is null)
        {
            return (SaveServiceResult.NotFound, null);
        }
        if (entity.Status == ServiceStatus.Archived)
        {
            return (SaveServiceResult.InvalidStatus, null);
        }

        entity.Status = ServiceStatus.Archived;
        entity.ArchivedAt = timeProvider.GetUtcNow().UtcDateTime;
        entity.ArchivedReason = reason.Trim();
        return await SaveWithResultAsync(entity, cancellationToken);
    }

    public async Task<(SaveServiceResult Result, ServiceDto? Service)> RestoreAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = await LoadAsync(id, cancellationToken);
        if (entity is null)
        {
            return (SaveServiceResult.NotFound, null);
        }
        if (entity.Status != ServiceStatus.Archived)
        {
            return (SaveServiceResult.InvalidStatus, null);
        }

        var keyControllerUrl = entity.Endpoints.FirstOrDefault(x => x.Kind == ServiceEndpointKind.KeyController)?.Url;
        var duplicate = await FindDuplicateAsync(id, entity.Name, entity.Environment, keyControllerUrl, cancellationToken);
        if (duplicate is not null)
        {
            return (duplicate.Value, null);
        }

        entity.Status = entity.ActivatedAt is null ? ServiceStatus.Draft : ServiceStatus.Paused;
        entity.ArchivedAt = null;
        entity.ArchivedReason = null;
        var result = await SaveWithResultAsync(entity, cancellationToken);
        if (result.Result == SaveServiceResult.Success)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public Task<(SaveServiceResult Result, ServiceDto? Service)> PauseAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(id, x => x.Status == ServiceStatus.Active, ServiceStatus.Paused, cancellationToken);

    public Task<(SaveServiceResult Result, ServiceDto? Service)> ResumeAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(id, x => x.Status == ServiceStatus.Paused && x.ActivatedAt != null, ServiceStatus.Active, cancellationToken);

    public async Task<bool> AddCredentialAsync(Guid serviceId, ServiceCredentialPurpose purpose, Guid secretId, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Services.AnyAsync(x => x.Id == serviceId, cancellationToken) ||
            await dbContext.ServiceCredentials.AnyAsync(x => x.ServiceId == serviceId && x.Purpose == purpose, cancellationToken))
        {
            return false;
        }

        dbContext.ServiceCredentials.Add(new ServiceCredential { ServiceId = serviceId, Purpose = purpose, SecretId = secretId });
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Guid?> RemoveCredentialAsync(Guid serviceId, ServiceCredentialPurpose purpose, CancellationToken cancellationToken = default)
    {
        var credential = await dbContext.ServiceCredentials.FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.Purpose == purpose, cancellationToken);
        if (credential is null)
        {
            return null;
        }

        dbContext.ServiceCredentials.Remove(credential);
        await dbContext.SaveChangesAsync(cancellationToken);
        return credential.SecretId;
    }

    public async Task<bool> MarkCredentialRotatedAsync(Guid serviceId, ServiceCredentialPurpose purpose, CancellationToken cancellationToken = default)
    {
        var credential = await dbContext.ServiceCredentials.FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.Purpose == purpose, cancellationToken);
        if (credential is null)
        {
            return false;
        }

        credential.RotatedAt = timeProvider.GetUtcNow().UtcDateTime;
        credential.LastValidatedAt = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RecordKeyControllerTestAsync(Guid id, KeyControllerTestDto test, CancellationToken cancellationToken = default)
    {
        var outcome = test.Outcome.Truncate(ServiceConfiguration.OutcomeLength);
        var message = test.Message?.Truncate(ServiceConfiguration.MessageLength);
        return await dbContext.Services.Where(x => x.Id == id).ExecuteUpdateAsync(x => x
            .SetProperty(s => s.KeyControllerTestedAt, test.TestedAt)
            .SetProperty(s => s.KeyControllerTestOutcome, outcome)
            .SetProperty(s => s.KeyControllerTestMessage, message)
            .SetProperty(s => s.KeyControllerTestStatusCode, test.StatusCode)
            .SetProperty(s => s.KeyControllerTestDurationMs, test.DurationMs)
            .SetProperty(s => s.KeyControllerTestKeyCount, test.KeyCount), cancellationToken) > 0;
    }

    public async Task<bool> ActivateAsync(Guid id, DateTime activatedAt, CancellationToken cancellationToken = default) =>
        await dbContext.Services.Where(x => x.Id == id && x.Status == ServiceStatus.Draft).ExecuteUpdateAsync(x => x
            .SetProperty(s => s.Status, ServiceStatus.Active)
            .SetProperty(s => s.ActivatedAt, activatedAt)
            .SetProperty(s => s.ConcurrencyStamp, Guid.NewGuid())
            .SetProperty(s => s.UpdatedAt, activatedAt), cancellationToken) > 0;

    public async Task<bool> RecordKeySyncAsync(Guid id, DateTime attemptedAt, bool succeeded, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Services.Where(x => x.Id == id);
        var updated = succeeded
            ? await query.ExecuteUpdateAsync(x => x
                .SetProperty(s => s.KeysSyncAttemptedAt, attemptedAt)
                .SetProperty(s => s.KeysSyncedAt, attemptedAt)
                .SetProperty(s => s.KeysStale, false)
                .SetProperty(s => s.KeysSyncFailures, 0)
                .SetProperty(s => s.KeysSyncSuccesses, s => s.KeysSyncSuccesses + 1), cancellationToken)
            : await query.ExecuteUpdateAsync(x => x
                .SetProperty(s => s.KeysSyncAttemptedAt, attemptedAt)
                .SetProperty(s => s.KeysStale, true)
                .SetProperty(s => s.KeysSyncFailures, s => s.KeysSyncFailures + 1)
                .SetProperty(s => s.KeysSyncSuccesses, 0), cancellationToken);
        return updated > 0;
    }

    public async Task<bool> MarkCredentialValidatedAsync(
        Guid serviceId, ServiceCredentialPurpose purpose, DateTime validatedAt, CancellationToken cancellationToken = default) =>
        await dbContext.ServiceCredentials.Where(x => x.ServiceId == serviceId && x.Purpose == purpose)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.LastValidatedAt, validatedAt), cancellationToken) > 0;

    public Task<List<Guid>> GetDueForKeySyncAsync(DateTime attemptedBefore, int limit, CancellationToken cancellationToken = default) =>
        dbContext.Services.AsNoTracking()
            .Where(x => x.Status == ServiceStatus.Active && (x.KeysSyncAttemptedAt == null || x.KeysSyncAttemptedAt < attemptedBefore))
            .OrderBy(x => x.KeysSyncAttemptedAt == null ? 0 : 1).ThenBy(x => x.KeysSyncAttemptedAt)
            .Select(x => x.Id)
            .Take(Math.Clamp(limit, 1, MaxPageSize))
            .ToListAsync(cancellationToken);

    /// <summary>Services, brugeren har adgang til. Administratorer (AllServices) ser alle.</summary>
    private IQueryable<Service> Visible(ServiceAccessDto access)
    {
        var query = dbContext.Services.AsNoTracking();
        if (access.AllServices)
        {
            return query;
        }

        var environments = access.Environments.Distinct().ToList();
        var serviceIds = access.ServiceIds.Distinct().ToList();
        return query.Where(x => environments.Contains(x.Environment) || serviceIds.Contains(x.Id));
    }

    private Task<Service?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Services
            .Include(x => x.Endpoints)
            .Include(x => x.Credentials)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    private async Task<SaveServiceResult?> FindDuplicateAsync(
        Guid? exceptId, string name, ServiceEnvironment environment, string? keyControllerUrl, CancellationToken cancellationToken)
    {
        var others = dbContext.Services.Where(x => x.Id != exceptId && x.Status != ServiceStatus.Archived && x.Environment == environment);
        if (await others.AnyAsync(x => x.Name == name, cancellationToken))
        {
            return SaveServiceResult.DuplicateName;
        }

        if (!string.IsNullOrWhiteSpace(keyControllerUrl))
        {
            var urlKey = ServiceMapper.UrlKey(keyControllerUrl);
            if (await others.AnyAsync(x => x.Endpoints.Any(e => e.Kind == ServiceEndpointKind.KeyController && e.UrlKey == urlKey), cancellationToken))
            {
                return SaveServiceResult.DuplicateKeyController;
            }
        }

        return null;
    }

    private async Task<(SaveServiceResult Result, ServiceDto? Service)> ChangeStatusAsync(
        Guid id, Func<Service, bool> allowed, ServiceStatus status, CancellationToken cancellationToken)
    {
        var entity = await LoadAsync(id, cancellationToken);
        if (entity is null)
        {
            return (SaveServiceResult.NotFound, null);
        }
        if (!allowed(entity))
        {
            return (SaveServiceResult.InvalidStatus, null);
        }

        entity.Status = status;
        return await SaveWithResultAsync(entity, cancellationToken);
    }

    private async Task<(SaveServiceResult Result, ServiceDto? Service)> SaveWithResultAsync(Service entity, CancellationToken cancellationToken)
    {
        var result = await SaveAsync(entity, cancellationToken);
        return (result, result == SaveServiceResult.Success ? entity.ToDto() : null);
    }

    /// <summary>
    /// Gemmer med et nyt concurrency-stempel. Har en anden ændret rækken imens, er resultatet ConcurrencyConflict.
    /// Rammer en anden registrering det unikke indeks (navn og miljø) samtidig, er resultatet DuplicateName.
    /// </summary>
    private async Task<SaveServiceResult> SaveAsync(Service entity, CancellationToken cancellationToken)
    {
        if (dbContext.Entry(entity).State != EntityState.Added)
        {
            entity.ConcurrencyStamp = Guid.NewGuid();
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return SaveServiceResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return SaveServiceResult.ConcurrencyConflict;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // SQLITE_CONSTRAINT_UNIQUE
            dbContext.ChangeTracker.Clear();
            return SaveServiceResult.DuplicateName;
        }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
