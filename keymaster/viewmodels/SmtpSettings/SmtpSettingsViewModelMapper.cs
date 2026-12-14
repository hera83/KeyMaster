using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Mail.Dtos;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.SmtpSettings;

public static class SmtpSettingsViewModelMapper
{
    public static IndexSmtpSettingsViewModel ToIndexSmtpSettingsViewModel(this SmtpSettingsDto settings) => new IndexSmtpSettingsViewModel
    {
        Host = settings.Host,
        Port = settings.Port,
        Security = settings.Security,
        UserName = settings.UserName,
        SenderAddress = settings.SenderAddress,
        SenderName = settings.SenderName,
        ConcurrencyStamp = settings.ConcurrencyStamp
    }.WithDisplay(settings);

    /// <summary>Felterne, der kun vises. Adgangskoden fyldes aldrig ud igen.</summary>
    public static IndexSmtpSettingsViewModel WithDisplay(this IndexSmtpSettingsViewModel model, SmtpSettingsDto settings)
    {
        model.NewPassword = null;
        model.HasPassword = settings.HasPassword;
        model.IsConfigured = settings.IsConfigured;
        model.UpdatedAt = settings.UpdatedAt;
        model.SecurityOptions = [.. Enum.GetValues<SmtpSecurity>().Select(x => new FilterOptionViewModel
        {
            Value = x.ToString(),
            Text = x.GetDisplayName(),
            Selected = x == model.Security
        })];
        model.SecurityHelp = [.. Enum.GetValues<SmtpSecurity>().Select(x => (x.GetDisplayName(), x.GetDisplayDescription()))];
        return model;
    }

    public static SaveSmtpSettingsDto ToSaveSmtpSettingsDto(this IndexSmtpSettingsViewModel model) => new()
    {
        Host = model.Host,
        Port = model.Port,
        Security = model.Security,
        UserName = model.UserName,
        NewPassword = model.NewPassword,
        RemovePassword = model.RemovePassword,
        SenderAddress = model.SenderAddress,
        SenderName = model.SenderName
    };

    public static TestMailSmtpSettingsViewModel ToTestMailSmtpSettingsViewModel(this SmtpSettingsDto settings, string? recipient) => new()
    {
        Recipient = recipient ?? string.Empty,
        IsConfigured = settings.IsConfigured,
        ServerText = settings.IsConfigured ? $"{settings.Host}:{settings.Port} ({settings.Security.GetDisplayName()})" : "Ikke sat op",
        SenderText = settings.SenderName is null ? settings.SenderAddress : $"{settings.SenderName} <{settings.SenderAddress}>"
    };
}
