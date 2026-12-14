using keymaster.Data.Models;
using keymaster.Infrastructure.Audit;
using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.ViewModels.Account;

/// <summary>Revisionslogens linjer for login, totrinsbekræftelse, genbekræftelse, log ud og skift af adgangskode.</summary>
public static class AccountViewModelMapper
{
    public const string LoginWithCode = "Med kode fra authenticator-appen.";
    public const string LoginWithRecoveryCode = "Med en gendannelseskode.";

    /// <summary>Lykkedes: aktøren er brugeren, selv om den ikke er logget ind på requesten endnu.</summary>
    public static AuditRecord ToLoginAuditRecord(this UserDto user, string? reason = null) => new()
    {
        Action = AuditActions.Login,
        ActorId = user.Id,
        ActorName = user.UserName,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Reason = reason
    };

    /// <summary>Totrinsbekræftelse slået til, under login eller fra profilen. Aktøren er brugeren selv.</summary>
    public static AuditRecord ToMfaEnabledAuditRecord(this UserDto user) => new()
    {
        Action = AuditActions.MfaEnabled,
        ActorId = user.Id,
        ActorName = user.UserName,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName
    };

    public static AuditRecord ToRecoveryCodeUsedAuditRecord(this UserDto user, int remaining) => new()
    {
        Action = AuditActions.RecoveryCodeUsed,
        ActorId = user.Id,
        ActorName = user.UserName,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Reason = $"{remaining} ubrugte gendannelseskoder tilbage."
    };

    public static AuditRecord ToReauthenticatedAuditRecord(AuditResult result, string? reason = null) => new()
    {
        Action = AuditActions.Reauthenticated,
        Result = result,
        Reason = reason
    };

    /// <summary>Beskeden til revisionsloggen, når en kode afvises.</summary>
    public static string ToAuditReason(this TwoFactorResult result) => result switch
    {
        TwoFactorResult.CodeAlreadyUsed => "Koden fra appen var allerede brugt.",
        TwoFactorResult.InvalidPassword => "Forkert adgangskode.",
        TwoFactorResult.NotAvailable => "Login-trinnet var ikke længere gyldigt.",
        TwoFactorResult.NotEnrolling => "Ingen tilmelding i gang.",
        _ => "Forkert kode."
    };

    /// <summary>Mislykkedes eller afvist: kun det brugernavn, der blev skrevet, gemmes (redigeret og afkortet i repositoriet).</summary>
    public static AuditRecord ToLoginFailedAuditRecord(string userName, AuditResult result, string reason) => new()
    {
        Action = AuditActions.Login,
        Result = result,
        ActorName = userName.Trim(),
        TargetType = AuditTargets.User,
        TargetName = userName.Trim(),
        Reason = reason
    };

    public static AuditRecord ToLogoutAuditRecord() => new() { Action = AuditActions.Logout };

    public static AuditRecord ToPasswordChangedAuditRecord(AuditResult result, string? reason = null) => new()
    {
        Action = AuditActions.PasswordChanged,
        Result = result,
        Reason = reason
    };
}
