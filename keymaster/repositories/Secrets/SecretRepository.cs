using keymaster.Data;
using keymaster.Infrastructure.Secrets;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Secrets.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Secrets;

public class SecretRepository(KeyMasterDbContext dbContext, SecretProtector protector, SecretKeyRing keyRing) : ISecretRepository
{
    private const int BatchSize = 100;

    public async Task<SecretDto> CreateAsync(CreateSecretDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        var protectedSecret = protector.Protect(dto.Value, SecretMapper.AssociatedData(entity.Id, entity.Purpose));
        entity.KeyId = protectedSecret.KeyId;
        entity.Ciphertext = protectedSecret.Ciphertext;

        dbContext.Secrets.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<SecretDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Secrets.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(SecretMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SecretDto?> ReplaceAsync(Guid id, string value, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Secrets.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var protectedSecret = protector.Protect(value, SecretMapper.AssociatedData(entity.Id, entity.Purpose));
        entity.KeyId = protectedSecret.KeyId;
        entity.Ciphertext = protectedSecret.Ciphertext;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<string?> RevealAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Secrets.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Purpose, x.Ciphertext })
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null ? null : protector.Unprotect(entity.Ciphertext, SecretMapper.AssociatedData(entity.Id, entity.Purpose));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Secrets.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<List<SecretKeyUsageDto>> GetKeyUsageAsync(CancellationToken cancellationToken = default)
    {
        var counts = await dbContext.Secrets.AsNoTracking()
            .GroupBy(x => x.KeyId)
            .Select(x => new { KeyId = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);

        return counts
            .Select(x => new SecretKeyUsageDto
            {
                KeyId = x.KeyId,
                Count = x.Count,
                IsCurrent = x.KeyId == keyRing.CurrentKeyId,
                IsLoaded = keyRing.CanDecrypt(x.KeyId)
            })
            .OrderByDescending(x => x.IsCurrent)
            .ThenBy(x => x.KeyId, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<SecretReencryptResultDto> ReencryptAsync(int maxRows, CancellationToken cancellationToken = default)
    {
        var result = new SecretReencryptResultDto();
        var previousKeyIds = keyRing.PreviousKeyIds.ToList();
        var attempted = new HashSet<Guid>();

        while (previousKeyIds.Count > 0 && result.Reencrypted + result.Changed < maxRows)
        {
            var take = Math.Min(BatchSize, maxRows - result.Reencrypted - result.Changed);
            var rows = await dbContext.Secrets.AsNoTracking()
                .Where(x => previousKeyIds.Contains(x.KeyId) && !attempted.Contains(x.Id))
                .OrderBy(x => x.Id)
                .Select(x => new { x.Id, x.Purpose, x.Ciphertext })
                .Take(take)
                .ToListAsync(cancellationToken);
            if (rows.Count == 0)
            {
                break;
            }

            foreach (var row in rows)
            {
                attempted.Add(row.Id);
                var associatedData = SecretMapper.AssociatedData(row.Id, row.Purpose);
                var protectedSecret = protector.Protect(protector.Unprotect(row.Ciphertext, associatedData), associatedData);

                // Kun hvis rækken stadig har den gamle ciphertext. Ellers er den erstattet imens (og har dermed den aktuelle nøgle).
                var updated = await dbContext.Secrets
                    .Where(x => x.Id == row.Id && x.Ciphertext == row.Ciphertext)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.KeyId, protectedSecret.KeyId)
                        .SetProperty(x => x.Ciphertext, protectedSecret.Ciphertext)
                        .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken);
                if (updated == 1)
                {
                    result.Reencrypted++;
                }
                else
                {
                    result.Changed++;
                }
            }
        }

        result.Remaining = previousKeyIds.Count == 0 ? 0 : await dbContext.Secrets.CountAsync(x => previousKeyIds.Contains(x.KeyId), cancellationToken);
        var loadedKeyIds = keyRing.KeyIds.ToList();
        result.UnknownKey = await dbContext.Secrets.CountAsync(x => !loadedKeyIds.Contains(x.KeyId), cancellationToken);
        return result;
    }
}
