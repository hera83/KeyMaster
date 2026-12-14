using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Repositories.RemoteKeys.Mappers;

public static class RemoteKeyMapper
{
    /// <summary>
    /// Nøgler, der kan få påmindelser om udløb: til stede på servicen, aktive, med udløb, ikke tilbagekaldt og på en aktiv
    /// eller pauset service. Bruges både til at finde nøglerne og til at annullere påmindelser, der ikke længere passer.
    /// </summary>
    public static readonly Expression<Func<RemoteKey, bool>> CanGetRemindersExpression = x =>
        x.State == RemoteKeyState.Present && x.IsActive && x.ExpiresAt != null &&
        (x.Metadata == null || x.Metadata.RevokedAt == null) &&
        (x.Service!.Status == ServiceStatus.Active || x.Service.Status == ServiceStatus.Paused);

    public static readonly Expression<Func<RemoteKey, RemoteKeyDto>> ToDtoExpression = x => new RemoteKeyDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        RemoteId = x.RemoteId,
        Name = x.Name,
        KeyPreview = x.KeyPreview,
        IsActive = x.IsActive,
        ContactName = x.ContactName,
        ContactNote = x.ContactNote,
        ExpiresAt = x.ExpiresAt,
        RolledOverAt = x.RolledOverAt,
        RemoteCreatedAt = x.RemoteCreatedAt,
        RemoteUpdatedAt = x.RemoteUpdatedAt,
        LastSeenAt = x.LastSeenAt,
        State = x.State,
        RemovedAt = x.RemovedAt,
        ExpiryRevision = x.ExpiryRevision,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<RemoteKey, RemoteKeyListItemDto>> ToListItemExpression = x => new RemoteKeyListItemDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        ServiceName = x.Service!.Name,
        ServiceEnvironment = x.Service.Environment,
        ServiceStatus = x.Service.Status,
        ServiceKeysStale = x.Service.KeysStale,
        ServiceKeysSyncedAt = x.Service.KeysSyncedAt,
        RemoteId = x.RemoteId,
        Name = x.Name,
        KeyPreview = x.KeyPreview,
        IsActive = x.IsActive,
        ContactName = x.ContactName,
        ContactNote = x.ContactNote,
        ExpiresAt = x.ExpiresAt,
        State = x.State,
        ConsumerId = x.Metadata != null ? x.Metadata.ConsumerId : null,
        ConsumerName = x.Metadata != null && x.Metadata.Consumer != null ? x.Metadata.Consumer.Name : null,
        IsSystemKey = x.Metadata != null && x.Metadata.IsSystemKey,
        PendingOperation = x.Metadata != null ? x.Metadata.PendingOperation : null,
        RevokedAt = x.Metadata != null ? x.Metadata.RevokedAt : null
    };

    private static readonly Func<RemoteKey, RemoteKeyDto> CompiledToDto = ToDtoExpression.Compile();

    /// <summary>
    /// Nøglens status. Rækkefølgen er vigtig: tilbagekaldt, fjernet, ukendt udfald, deaktiveret, udløbet, aktiv.
    /// Filteret i RemoteKeyRepository.SearchAsync følger de samme regler.
    /// </summary>
    public static KeyStatus StatusOf(
        RemoteKeyState state, bool isActive, DateTime? expiresAt, KeyPendingOperation? pending, DateTime? revokedAt, DateTime now) =>
        revokedAt is not null ? KeyStatus.Revoked
        : state == RemoteKeyState.Removed ? KeyStatus.Removed
        : pending is not null ? KeyStatus.UnknownOutcome
        : !isActive ? KeyStatus.Inactive
        : expiresAt is { } expires && DateTime.SpecifyKind(expires, DateTimeKind.Utc) <= now ? KeyStatus.Expired
        : KeyStatus.Active;

    public static RemoteKeyDto ToDto(this RemoteKey entity) => CompiledToDto(entity);

    public static RemoteKey ToEntity(this RemoteKeySnapshotItemDto dto, Guid serviceId, DateTime seenAt)
    {
        var entity = new RemoteKey { ServiceId = serviceId, RemoteId = dto.RemoteId, LastSeenAt = seenAt, State = RemoteKeyState.Present };
        dto.ApplyTo(entity);

        // En ny nøgle starter på revision 0, også når den har et udløb. Kun senere ændringer tæller op.
        entity.ExpiryRevision = 0;
        return entity;
    }

    /// <summary>Kopierer servicens felter til rækken. True, hvis noget ændrede sig. Udløbsrevisionen tælles op, når udløbet ændres.</summary>
    public static bool ApplyTo(this RemoteKeySnapshotItemDto dto, RemoteKey entity)
    {
        var changed = entity.Name != dto.Name ||
                      entity.KeyPreview != dto.KeyPreview ||
                      entity.IsActive != dto.IsActive ||
                      entity.ContactName != dto.ContactName ||
                      entity.ContactNote != dto.ContactNote ||
                      entity.ExpiresAt != dto.ExpiresAt ||
                      entity.RolledOverAt != dto.RolledOverAt ||
                      entity.RemoteCreatedAt != dto.RemoteCreatedAt ||
                      entity.RemoteUpdatedAt != dto.RemoteUpdatedAt;

        if (entity.ExpiresAt != dto.ExpiresAt)
        {
            entity.ExpiryRevision++;
        }

        entity.Name = dto.Name;
        entity.KeyPreview = dto.KeyPreview;
        entity.IsActive = dto.IsActive;
        entity.ContactName = dto.ContactName;
        entity.ContactNote = dto.ContactNote;
        entity.ExpiresAt = dto.ExpiresAt;
        entity.RolledOverAt = dto.RolledOverAt;
        entity.RemoteCreatedAt = dto.RemoteCreatedAt;
        entity.RemoteUpdatedAt = dto.RemoteUpdatedAt;
        return changed;
    }
}
