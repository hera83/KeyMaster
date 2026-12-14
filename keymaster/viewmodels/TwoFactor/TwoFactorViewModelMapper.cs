using keymaster.Infrastructure.Audit;
using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.ViewModels.TwoFactor;

public static class TwoFactorViewModelMapper
{
    public static IndexTwoFactorViewModel ToIndexTwoFactorViewModel(this TwoFactorStatusDto status, bool required) => new()
    {
        Enabled = status.Enabled,
        EnabledAt = status.EnabledAt,
        RemainingRecoveryCodes = status.RemainingRecoveryCodes,
        Required = required
    };

    public static AuditRecord ToMfaDisabledAuditRecord(this UserDto user) => new()
    {
        Action = AuditActions.MfaDisabled,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName
    };

    public static AuditRecord ToRecoveryCodesRegeneratedAuditRecord(Guid userId, string userName) => new()
    {
        Action = AuditActions.RecoveryCodesRegenerated,
        TargetType = AuditTargets.User,
        TargetId = userId.ToString(),
        TargetName = userName
    };
}
