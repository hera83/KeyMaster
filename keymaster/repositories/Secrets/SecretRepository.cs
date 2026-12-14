using keymaster.Data;
using keymaster.Infrastructure.Secrets;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Secrets.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Secrets;

public class SecretRepository(KeyMasterDbContext dbContext, SecretProtector protector) : ISecretRepository
{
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
}
