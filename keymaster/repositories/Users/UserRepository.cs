using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.Users.Dtos;
using keymaster.Repositories.Users.Interfaces;
using keymaster.Repositories.Users.Mappers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Users;

public class UserRepository(KeyMasterDbContext dbContext) : IUserRepository
{
    private static readonly PasswordHasher<User> Hasher = new();

    // Bruges, når brugernavnet ikke findes, så svartiden ikke afslører, om brugeren findes.
    private static readonly string DummyHash = Hasher.HashPassword(new User(), Guid.NewGuid().ToString());

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(cancellationToken);

    public Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking()
            .OrderBy(x => x.UserName)
            .Select(UserMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(UserMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<UserDto?> ValidateCredentialsAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.UserName == userName.Trim(), cancellationToken);
        if (entity is null || !entity.IsActive)
        {
            Hasher.VerifyHashedPassword(new User(), DummyHash, password);
            return null;
        }

        var result = Hasher.VerifyHashedPassword(entity, entity.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            entity.PasswordHash = Hasher.HashPassword(entity, password);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return entity.ToDto();
    }

    public async Task<bool> VerifyPasswordAsync(Guid id, string password, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null || !entity.IsActive)
        {
            Hasher.VerifyHashedPassword(new User(), DummyHash, password);
            return false;
        }

        return Hasher.VerifyHashedPassword(entity, entity.PasswordHash, password) != PasswordVerificationResult.Failed;
    }

    public async Task<bool> RecordLoginAsync(Guid id, DateTime loginAt, CancellationToken cancellationToken = default) =>
        await dbContext.Users.Where(x => x.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LastLoginAt, loginAt), cancellationToken) > 0;

    public async Task<UserDto?> CreateAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(x => x.UserName == dto.UserName.Trim(), cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity();
        entity.PasswordHash = Hasher.HashPassword(entity, dto.Password);
        dbContext.Users.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<UserDto?> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> SetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.PasswordHash = Hasher.HashPassword(entity, newPassword);
        entity.SecurityStamp = Guid.NewGuid();
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<UserDto?> ChangePasswordAsync(Guid id, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null || Hasher.VerifyHashedPassword(entity, entity.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        entity.PasswordHash = Hasher.HashPassword(entity, newPassword);
        entity.SecurityStamp = Guid.NewGuid();
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Users.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<UserTwoFactorDto?> GetTwoFactorAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var twoFactor = await dbContext.Users.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(UserMapper.ToTwoFactorDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
        if (twoFactor?.TotpSecretId is not null)
        {
            twoFactor.RemainingRecoveryCodes = await dbContext.UserRecoveryCodes
                .CountAsync(x => x.UserId == id && x.UsedAt == null, cancellationToken);
        }

        return twoFactor;
    }

    public async Task<bool> SetPendingTotpSecretAsync(Guid id, Guid? secretId, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.PendingTotpSecretId = secretId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<UserDto?> EnableTwoFactorAsync(Guid id, EnableTwoFactorDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.TotpSecretId = dto.TotpSecretId;
        entity.PendingTotpSecretId = null;
        entity.TwoFactorEnabledAt = dto.EnabledAt;
        entity.LastTotpTimeStep = dto.ConfirmedTimeStep;
        entity.SecurityStamp = Guid.NewGuid();

        await dbContext.UserRecoveryCodes.Where(x => x.UserId == id).ExecuteDeleteAsync(cancellationToken);
        dbContext.UserRecoveryCodes.AddRange(dto.RecoveryCodeHashes.Select(x => x.ToRecoveryCode(id)));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<UserDto?> DisableTwoFactorAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.TotpSecretId = null;
        entity.PendingTotpSecretId = null;
        entity.TwoFactorEnabledAt = null;
        entity.LastTotpTimeStep = null;
        entity.SecurityStamp = Guid.NewGuid();

        await dbContext.UserRecoveryCodes.Where(x => x.UserId == id).ExecuteDeleteAsync(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> ReplaceRecoveryCodesAsync(Guid id, IReadOnlyCollection<string> codeHashes, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (!await dbContext.Users.AnyAsync(x => x.Id == id && x.TotpSecretId != null, cancellationToken))
        {
            return false;
        }

        await dbContext.UserRecoveryCodes.Where(x => x.UserId == id).ExecuteDeleteAsync(cancellationToken);
        dbContext.UserRecoveryCodes.AddRange(codeHashes.Select(x => x.ToRecoveryCode(id)));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryUseTotpTimeStepAsync(Guid id, long timeStep, CancellationToken cancellationToken = default) =>
        // Atomisk: kun ét kald kan bruge et tidsvindue, også når to requests kommer samtidig.
        await dbContext.Users
            .Where(x => x.Id == id && x.TotpSecretId != null && (x.LastTotpTimeStep == null || x.LastTotpTimeStep < timeStep))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LastTotpTimeStep, timeStep), cancellationToken) > 0;

    public async Task<bool> TryUseRecoveryCodeAsync(Guid id, string codeHash, DateTime usedAt, CancellationToken cancellationToken = default) =>
        // Atomisk: en kode kan kun bruges én gang.
        await dbContext.UserRecoveryCodes
            .Where(x => x.UserId == id && x.CodeHash == codeHash && x.UsedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.UsedAt, usedAt), cancellationToken) > 0;
}
