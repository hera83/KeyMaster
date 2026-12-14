using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.UserServiceScopes.Dtos;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.ViewModels.Users;

public static class UsersViewModelMapper
{
    public static IndexUsersViewModel ToIndexUsersViewModel(this List<UserDto> users, Guid? currentUserId, Func<UserRole, bool> twoFactorRequired) => new()
    {
        Users = users.Select(x => new UserListItemViewModel
        {
            Id = x.Id,
            UserName = x.UserName,
            DisplayName = x.DisplayName,
            Role = x.Role,
            IsActive = x.IsActive,
            LastLoginAt = x.LastLoginAt,
            IsCurrentUser = x.Id == currentUserId,
            TwoFactorEnabled = x.TwoFactorEnabled,
            TwoFactorRequired = twoFactorRequired(x.Role)
        }).ToList(),
        MfaRequiredForPrivilegedRoles = twoFactorRequired(UserRole.Administrator)
    };

    public static CreateUserDto ToCreateUserDto(this CreateUsersViewModel model) => new()
    {
        UserName = model.UserName,
        DisplayName = model.DisplayName,
        Password = model.Password,
        Role = model.Role
    };

    public static EditUsersViewModel ToEditUsersViewModel(this UserDto user, Guid? currentUserId) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        Role = user.Role,
        IsActive = user.IsActive,
        IsCurrentUser = user.Id == currentUserId,
        TwoFactorEnabled = user.TwoFactorEnabled,
        TwoFactorEnabledAt = user.TwoFactorEnabledAt
    };

    /// <summary>Felterne, der kun vises, fyldes igen, når en POST fejler.</summary>
    public static void FillDisplayFields(this EditUsersViewModel model, UserDto user)
    {
        model.UserName = user.UserName;
        model.TwoFactorEnabled = user.TwoFactorEnabled;
        model.TwoFactorEnabledAt = user.TwoFactorEnabledAt;
    }

    public static UpdateUserDto ToUpdateUserDto(this EditUsersViewModel model) => new()
    {
        DisplayName = model.DisplayName,
        Role = model.Role,
        IsActive = model.IsActive
    };

    public static ResetPasswordUsersViewModel ToResetPasswordUsersViewModel(this UserDto user) => new()
    {
        Id = user.Id,
        UserName = user.UserName
    };

    // Revisionsloggen: linjerne bygges ud fra det, der faktisk er gemt (UserDto før og efter).

    public static AuditRecord ToCreatedAuditRecord(this UserDto user) => new()
    {
        Action = AuditActions.UserCreated,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Changes = AuditChanges.Values(
            ("Visningsnavn", user.DisplayName),
            ("Rolle", user.Role.GetDisplayName()),
            ("Aktiv", AuditChanges.YesNo(user.IsActive)))
    };

    public static AuditRecord ToUpdatedAuditRecord(this UserDto before, UserDto after) => new()
    {
        Action = AuditActions.UserUpdated,
        TargetType = AuditTargets.User,
        TargetId = after.Id.ToString(),
        TargetName = after.UserName,
        Changes = AuditChanges.Describe(
            ("Visningsnavn", before.DisplayName, after.DisplayName),
            ("Rolle", before.Role.GetDisplayName(), after.Role.GetDisplayName()),
            ("Aktiv", AuditChanges.YesNo(before.IsActive), AuditChanges.YesNo(after.IsActive)))
    };

    public static AuditRecord ToPasswordResetAuditRecord(this UserDto user) => new()
    {
        Action = AuditActions.UserPasswordReset,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName
    };

    public static AuditRecord ToMfaResetAuditRecord(this UserDto user, AuditResult result, string? reason) => new()
    {
        Action = AuditActions.UserMfaReset,
        Result = result,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Reason = reason
    };

    public static AuditRecord ToDeletedAuditRecord(this UserDto user, AuditResult result, string? reason = null) => new()
    {
        Action = AuditActions.UserDeleted,
        Result = result,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Reason = reason,
        Changes = result == AuditResult.Success ? AuditChanges.Values(("Rolle", user.Role.GetDisplayName())) : null
    };

    public static AccessUsersViewModel ToAccessUsersViewModel(
        this UserDto user, UserServiceAccessDto access, List<ServiceSummaryDto> services) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        RoleText = user.Role.GetDisplayName(),
        IsAdministrator = user.Role == UserRole.Administrator,
        SelectedEnvironments = access.Environments,
        SelectedServiceIds = access.ServiceIds,
        Environments = [.. Enum.GetValues<ServiceEnvironment>().Select(x => new AccessOptionViewModel
        {
            Value = x.ToString(),
            Text = x.GetDisplayName(),
            Selected = access.Environments.Contains(x)
        })],
        Services = [.. services.Select(x => new AccessOptionViewModel
        {
            Value = x.Id.ToString(),
            Text = x.Name,
            Detail = x.Status == ServiceStatus.Archived
                ? $"{x.Environment.GetDisplayName()} · arkiveret"
                : x.Environment.GetDisplayName(),
            Selected = access.ServiceIds.Contains(x.Id)
        })]
    };

    public static UserServiceAccessDto ToUserServiceAccessDto(this AccessUsersViewModel model) => new()
    {
        Environments = [.. model.SelectedEnvironments.Where(Enum.IsDefined).Distinct()],
        ServiceIds = [.. model.SelectedServiceIds.Distinct()]
    };

    public static AuditRecord ToServiceAccessChangedAuditRecord(
        this UserDto user, UserServiceAccessDto before, UserServiceAccessDto after, List<ServiceSummaryDto> services) => new()
    {
        Action = AuditActions.UserServiceAccessChanged,
        TargetType = AuditTargets.User,
        TargetId = user.Id.ToString(),
        TargetName = user.UserName,
        Changes = AuditChanges.Describe(
            ("Miljøer", EnvironmentsText(before.Environments), EnvironmentsText(after.Environments)),
            ("Services", ServicesText(before.ServiceIds, services), ServicesText(after.ServiceIds, services)))
    };

    private static string EnvironmentsText(List<ServiceEnvironment> environments) =>
        environments.Count == 0 ? "Ingen" : string.Join(", ", environments.Order().Select(x => x.GetDisplayName()));

    private static string ServicesText(List<Guid> serviceIds, List<ServiceSummaryDto> services) =>
        serviceIds.Count == 0
            ? "Ingen"
            : string.Join(", ", services.Where(x => serviceIds.Contains(x.Id)).Select(x => $"{x.Name} ({x.Environment.GetDisplayName()})").Order());
}
