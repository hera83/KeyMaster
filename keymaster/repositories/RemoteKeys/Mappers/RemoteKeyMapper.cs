using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Repositories.RemoteKeys.Mappers;

public static class RemoteKeyMapper
{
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

    private static readonly Func<RemoteKey, RemoteKeyDto> CompiledToDto = ToDtoExpression.Compile();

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
