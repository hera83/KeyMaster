using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.KeyMetadataEntries.Interfaces;
using keymaster.Repositories.KeyMetadataEntries.Mappers;
using keymaster.Repositories.Services.Dtos;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.KeyMetadataEntries;

public class KeyMetadataEntryRepository(KeyMasterDbContext dbContext) : IKeyMetadataEntryRepository
{
    public Task<KeyMetadataEntryDto?> GetByRemoteKeyAsync(Guid remoteKeyId, CancellationToken cancellationToken = default) =>
        dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.RemoteKeyId == remoteKeyId)
            .Select(KeyMetadataEntryMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<KeyMetadataEntryDto> SaveAsync(Guid serviceId, Guid remoteKeyId, SaveKeyMetadataDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await GetOrAddAsync(serviceId, remoteKeyId, cancellationToken);
        dto.ApplyTo(entity);
        entity.OutcomeNote = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByRemoteKeyAsync(remoteKeyId, cancellationToken))!;
    }

    public Task ClearOutcomeNoteAsync(Guid remoteKeyId, CancellationToken cancellationToken = default) =>
        dbContext.KeyMetadataEntries.Where(x => x.RemoteKeyId == remoteKeyId && x.OutcomeNote != null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.OutcomeNote, (string?)null)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);

    public Task<KeyMetadataEntryDto?> GetSystemKeyAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && x.IsSystemKey && x.RemoteKeyId != null)
            .OrderByDescending(x => x.UpdatedAt)
            .Select(KeyMetadataEntryMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task SetSystemKeyAsync(Guid serviceId, Guid remoteKeyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.KeyMetadataEntries.Where(x => x.ServiceId == serviceId && x.IsSystemKey && x.RemoteKeyId != remoteKeyId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsSystemKey, false), cancellationToken);
        var entity = await GetOrAddAsync(serviceId, remoteKeyId, cancellationToken);
        entity.IsSystemKey = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<int> ClearSystemKeyAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.KeyMetadataEntries.Where(x => x.ServiceId == serviceId && x.IsSystemKey)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsSystemKey, false), cancellationToken);

    public async Task MarkRevokedAsync(Guid serviceId, Guid remoteKeyId, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        var entity = await GetOrAddAsync(serviceId, remoteKeyId, cancellationToken);
        entity.RevokedAt = revokedAt;
        entity.IsSystemKey = false;
        entity.PendingOperation = null;
        entity.PendingSince = null;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<KeyMetadataEntryDto> AddPendingCreateAsync(
        Guid serviceId, string name, DateTime since, SaveKeyMetadataDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new KeyMetadataEntry
        {
            ServiceId = serviceId,
            PendingOperation = KeyPendingOperation.Create,
            PendingName = name,
            PendingSince = since
        };
        dto.ApplyTo(entity);
        dbContext.KeyMetadataEntries.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.Id == entity.Id)
            .Select(KeyMetadataEntryMapper.ToDtoExpression)
            .FirstAsync(cancellationToken);
    }

    public async Task SetPendingRolloverAsync(Guid serviceId, Guid remoteKeyId, DateTime since, CancellationToken cancellationToken = default)
    {
        var entity = await GetOrAddAsync(serviceId, remoteKeyId, cancellationToken);
        entity.PendingOperation = KeyPendingOperation.Rollover;
        entity.PendingSince = since;
        entity.OutcomeNote = null;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<List<KeyMetadataEntryDto>> GetPendingAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && x.PendingOperation != null)
            .OrderBy(x => x.PendingSince)
            .Select(KeyMetadataEntryMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<PendingKeyCreateDto>> GetPendingCreatesAsync(ServiceAccessDto access, Guid? serviceId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.PendingOperation == KeyPendingOperation.Create && x.RemoteKeyId == null && x.Service!.Status != ServiceStatus.Archived);
        if (serviceId is { } id)
        {
            query = query.Where(x => x.ServiceId == id);
        }
        if (!access.AllServices)
        {
            var environments = access.Environments.Distinct().ToList();
            var serviceIds = access.ServiceIds.Distinct().ToList();
            query = query.Where(x => environments.Contains(x.Service!.Environment) || serviceIds.Contains(x.ServiceId));
        }

        return query.OrderByDescending(x => x.PendingSince)
            .Select(KeyMetadataEntryMapper.ToPendingCreateExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> LinkPendingCreateAsync(Guid id, Guid remoteKeyId, string note, CancellationToken cancellationToken = default) =>
        await dbContext.KeyMetadataEntries
            .Where(x => x.Id == id && x.PendingOperation == KeyPendingOperation.Create && x.RemoteKeyId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RemoteKeyId, remoteKeyId)
                .SetProperty(x => x.PendingOperation, (KeyPendingOperation?)null)
                .SetProperty(x => x.PendingSince, (DateTime?)null)
                .SetProperty(x => x.OutcomeNote, note)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> ResolvePendingAsync(Guid id, string? note, CancellationToken cancellationToken = default) =>
        await dbContext.KeyMetadataEntries
            .Where(x => x.Id == id && x.PendingOperation != null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.PendingOperation, (KeyPendingOperation?)null)
                .SetProperty(x => x.PendingSince, (DateTime?)null)
                .SetProperty(x => x.OutcomeNote, note)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.KeyMetadataEntries.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private async Task<KeyMetadataEntry> GetOrAddAsync(Guid serviceId, Guid remoteKeyId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.KeyMetadataEntries.FirstOrDefaultAsync(x => x.RemoteKeyId == remoteKeyId, cancellationToken);
        if (entity is not null)
        {
            return entity;
        }

        entity = new KeyMetadataEntry { ServiceId = serviceId, RemoteKeyId = remoteKeyId };
        dbContext.KeyMetadataEntries.Add(entity);
        return entity;
    }
}
