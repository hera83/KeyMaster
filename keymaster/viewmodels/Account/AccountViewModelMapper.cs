using keymaster.Data.Models;
using keymaster.Infrastructure.Audit;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.ViewModels.Account;

/// <summary>Revisionslogens linjer for login, log ud og skift af adgangskode.</summary>
public static class AccountViewModelMapper
{
    /// <summary>Lykkedes: aktøren er brugeren, selv om den ikke er logget ind på requesten endnu.</summary>
    public static AuditRecord ToLoginAuditRecord(this UserDto user) => new()
    {
        Action = AuditActions.Login,
        ActorId = user.Id,
        ActorName = user.UserName,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName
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
