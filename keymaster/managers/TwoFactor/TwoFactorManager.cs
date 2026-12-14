using System.Security.Cryptography;
using System.Text;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Settings;
using keymaster.Infrastructure.Secrets;
using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Managers.TwoFactor.Interfaces;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.SystemSettings.Interfaces;
using keymaster.Repositories.Users.Dtos;
using keymaster.Repositories.Users.Interfaces;

namespace keymaster.Managers.TwoFactor;

/// <summary>
/// Totrinsbekræftelse (TOTP) for brugerne: TOTP-hemmeligheden ligger i secret store, og brugeren og gendannelseskoderne i Users.
/// </summary>
public class TwoFactorManager(
    IUserRepository userRepository,
    ISecretRepository secretRepository,
    ISystemSettingRepository systemSettingRepository,
    IAuditTrail auditTrail,
    TimeProvider timeProvider) : ITwoFactorManager
{
    public async Task<UserDto?> GetUserForLoginAsync(Guid userId, Guid securityStamp, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        return user is { IsActive: true } && user.SecurityStamp == securityStamp ? user : null;
    }

    public async Task<TwoFactorStatusDto?> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        return twoFactor is null
            ? null
            : new TwoFactorStatusDto
            {
                Enabled = twoFactor.TotpSecretId is not null,
                EnabledAt = twoFactor.TwoFactorEnabledAt,
                RemainingRecoveryCodes = twoFactor.RemainingRecoveryCodes
            };
    }

    public async Task<TwoFactorEnrollmentDto?> StartEnrollmentAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (user is not { IsActive: true } || twoFactor is null || twoFactor.TotpSecretId is not null)
        {
            return null;
        }

        // Samme hemmelighed, indtil tilmeldingen er bekræftet, så en genindlæst side ikke giver en ny QR-kode.
        var sharedKey = twoFactor.PendingTotpSecretId is { } pendingId
            ? await secretRepository.RevealAsync(pendingId, cancellationToken)
            : null;
        if (sharedKey is null)
        {
            sharedKey = Base32Helper.Encode(Totp.GenerateSecret());
            var secret = await secretRepository.CreateAsync(
                new CreateSecretDto { Purpose = SecretPurposes.UserTotp, Value = sharedKey }, cancellationToken);
            await userRepository.SetPendingTotpSecretAsync(userId, secret.Id, cancellationToken);
            if (twoFactor.PendingTotpSecretId is { } oldId)
            {
                await secretRepository.DeleteAsync(oldId, cancellationToken);
            }
        }

        return new TwoFactorEnrollmentDto
        {
            SharedKey = sharedKey,
            AuthenticatorUri = Totp.CreateUri(user.UserName, Base32Helper.Decode(sharedKey)!)
        };
    }

    public async Task<TwoFactorOutcomeDto> ConfirmEnrollmentAsync(Guid userId, string code, Guid? loginStamp, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is not { IsActive: true } || (loginStamp is not null && user.SecurityStamp != loginStamp))
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotAvailable);
        }

        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (twoFactor is not { TotpSecretId: null, PendingTotpSecretId: { } pendingId })
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotEnrolling);
        }

        var key = await RevealKeyAsync(pendingId, cancellationToken);
        if (key is null)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotEnrolling);
        }

        var now = timeProvider.GetUtcNow();
        if (Totp.FindTimeStep(key, code, now) is not { } timeStep)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.InvalidCode);
        }

        var recoveryCodes = RecoveryCodes.Generate();
        var updated = await userRepository.EnableTwoFactorAsync(userId, new EnableTwoFactorDto
        {
            TotpSecretId = pendingId,
            ConfirmedTimeStep = timeStep,
            RecoveryCodeHashes = recoveryCodes.Select(x => RecoveryCodes.Hash(userId, x)).ToList(),
            EnabledAt = now.UtcDateTime
        }, cancellationToken);
        if (updated is null)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotAvailable);
        }

        if (loginStamp is not null)
        {
            await userRepository.RecordLoginAsync(userId, now.UtcDateTime, cancellationToken);
        }

        return new TwoFactorOutcomeDto
        {
            Result = TwoFactorResult.Success,
            User = updated,
            RecoveryCodes = recoveryCodes,
            RemainingRecoveryCodes = recoveryCodes.Count
        };
    }

    public async Task<TwoFactorOutcomeDto> VerifyLoginCodeAsync(Guid userId, Guid securityStamp, string code, CancellationToken cancellationToken = default)
    {
        var user = await GetUserForLoginAsync(userId, securityStamp, cancellationToken);
        var twoFactor = user is null ? null : await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (user is null || twoFactor?.TotpSecretId is not { } secretId)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotAvailable);
        }

        var result = await VerifyTotpAsync(userId, secretId, code, cancellationToken);
        if (result != TwoFactorResult.Success)
        {
            return TwoFactorOutcomeDto.Failed(result);
        }

        await userRepository.RecordLoginAsync(userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return new TwoFactorOutcomeDto { Result = result, User = user, RemainingRecoveryCodes = twoFactor.RemainingRecoveryCodes };
    }

    public async Task<TwoFactorOutcomeDto> RedeemRecoveryCodeAsync(Guid userId, Guid securityStamp, string code, CancellationToken cancellationToken = default)
    {
        var user = await GetUserForLoginAsync(userId, securityStamp, cancellationToken);
        var twoFactor = user is null ? null : await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (user is null || twoFactor?.TotpSecretId is null)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotAvailable);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!await UseRecoveryCodeAsync(userId, code, cancellationToken))
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.InvalidCode);
        }

        await userRepository.RecordLoginAsync(userId, now, cancellationToken);
        return new TwoFactorOutcomeDto
        {
            Result = TwoFactorResult.Success,
            User = user,
            UsedRecoveryCode = true,
            RemainingRecoveryCodes = twoFactor.RemainingRecoveryCodes - 1
        };
    }

    public async Task<TwoFactorOutcomeDto> ReauthenticateAsync(Guid userId, string password, string? code, CancellationToken cancellationToken = default)
    {
        if (!await userRepository.VerifyPasswordAsync(userId, password, cancellationToken))
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.InvalidPassword);
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (user is not { IsActive: true } || twoFactor is null)
        {
            return TwoFactorOutcomeDto.Failed(TwoFactorResult.NotAvailable);
        }

        if (twoFactor.TotpSecretId is not { } secretId)
        {
            return new TwoFactorOutcomeDto { Result = TwoFactorResult.Success, User = user };
        }

        if (RecoveryCodes.LooksLikeRecoveryCode(code))
        {
            return await UseRecoveryCodeAsync(userId, code!, cancellationToken)
                ? new TwoFactorOutcomeDto
                {
                    Result = TwoFactorResult.Success,
                    User = user,
                    UsedRecoveryCode = true,
                    RemainingRecoveryCodes = twoFactor.RemainingRecoveryCodes - 1
                }
                : TwoFactorOutcomeDto.Failed(TwoFactorResult.InvalidCode);
        }

        var result = await VerifyTotpAsync(userId, secretId, code ?? string.Empty, cancellationToken);
        return result == TwoFactorResult.Success
            ? new TwoFactorOutcomeDto { Result = result, User = user, RemainingRecoveryCodes = twoFactor.RemainingRecoveryCodes }
            : TwoFactorOutcomeDto.Failed(result);
    }

    public async Task<List<string>?> RegenerateRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var recoveryCodes = RecoveryCodes.Generate();
        var replaced = await userRepository.ReplaceRecoveryCodesAsync(
            userId, recoveryCodes.Select(x => RecoveryCodes.Hash(userId, x)).ToList(), cancellationToken);
        return replaced ? recoveryCodes : null;
    }

    public async Task<UserDto?> DisableAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (twoFactor is null)
        {
            return null;
        }

        // Først fjernes henvisningerne fra brugeren, så slettes hemmelighederne.
        var updated = await userRepository.DisableTwoFactorAsync(userId, cancellationToken);
        await DeleteSecretsAsync(twoFactor, cancellationToken);
        return updated;
    }

    public async Task<EmergencyMfaResetResult> EmergencyResetAsync(string userName, string code, CancellationToken cancellationToken = default)
    {
        // Kun et hash af brugernavn og kode gemmes, så samme konfiguration ikke nulstiller igen ved næste genstart.
        var marker = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(userName.Trim().ToLowerInvariant() + "\n" + code.Trim())));
        if ((await systemSettingRepository.GetAsync(SystemSettingKeys.EmergencyMfaReset, cancellationToken))?.Value == marker)
        {
            return EmergencyMfaResetResult.AlreadyUsed;
        }

        var user = (await userRepository.GetAllAsync(cancellationToken))
            .FirstOrDefault(x => string.Equals(x.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null)
        {
            return EmergencyMfaResetResult.UserNotFound;
        }

        if (user.Role != UserRole.Administrator || !user.IsActive)
        {
            return EmergencyMfaResetResult.NotAdministrator;
        }

        if (!user.TwoFactorEnabled || await DisableAsync(user.Id, cancellationToken) is null)
        {
            return EmergencyMfaResetResult.NotEnabled;
        }

        await systemSettingRepository.SaveAsync(new Dictionary<string, string?> { [SystemSettingKeys.EmergencyMfaReset] = marker }, cancellationToken);
        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.UserMfaEmergencyReset,
            TargetType = AuditTargets.User,
            TargetId = user.Id.ToString(),
            TargetName = user.UserName,
            Reason = "Nødadgang: totrinsbekræftelsen er nulstillet fra konfigurationen (Security:EmergencyMfaReset) ved opstart. " +
                     "Brugeren er logget ud og skal tilmelde sig igen ved næste login."
        }, cancellationToken);
        return EmergencyMfaResetResult.Reset;
    }

    public async Task<bool> DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var twoFactor = await userRepository.GetTwoFactorAsync(userId, cancellationToken);
        if (twoFactor is null || !await userRepository.DeleteAsync(userId, cancellationToken))
        {
            return false;
        }

        // Gendannelseskoderne slettes af databasen (cascade). Hemmelighederne ligger i Secrets og slettes her.
        await DeleteSecretsAsync(twoFactor, cancellationToken);
        return true;
    }

    private async Task<TwoFactorResult> VerifyTotpAsync(Guid userId, Guid secretId, string code, CancellationToken cancellationToken)
    {
        var key = await RevealKeyAsync(secretId, cancellationToken);
        if (key is null || Totp.FindTimeStep(key, code, timeProvider.GetUtcNow()) is not { } timeStep)
        {
            return TwoFactorResult.InvalidCode;
        }

        return await userRepository.TryUseTotpTimeStepAsync(userId, timeStep, cancellationToken)
            ? TwoFactorResult.Success
            : TwoFactorResult.CodeAlreadyUsed;
    }

    private Task<bool> UseRecoveryCodeAsync(Guid userId, string code, CancellationToken cancellationToken) =>
        RecoveryCodes.LooksLikeRecoveryCode(code)
            ? userRepository.TryUseRecoveryCodeAsync(userId, RecoveryCodes.Hash(userId, code), timeProvider.GetUtcNow().UtcDateTime, cancellationToken)
            : Task.FromResult(false);

    private async Task<byte[]?> RevealKeyAsync(Guid secretId, CancellationToken cancellationToken)
    {
        var sharedKey = await secretRepository.RevealAsync(secretId, cancellationToken);
        return sharedKey is null ? null : Base32Helper.Decode(sharedKey);
    }

    private async Task DeleteSecretsAsync(UserTwoFactorDto twoFactor, CancellationToken cancellationToken)
    {
        foreach (var secretId in new[] { twoFactor.TotpSecretId, twoFactor.PendingTotpSecretId }.OfType<Guid>())
        {
            await secretRepository.DeleteAsync(secretId, cancellationToken);
        }
    }
}
