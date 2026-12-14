using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Repositories.NotificationProfiles.Dtos;

namespace keymaster.ViewModels.Shared;

public static class NotificationRuleViewModelMapper
{
    /// <summary>
    /// Formularen for et scope. Arver scopet, er felterne udfyldt med den arvede regel, så Overskriv starter fra den.
    /// </summary>
    public static NotificationRuleFormViewModel ToNotificationRuleFormViewModel(this NotificationRuleViewDto view, bool canEdit)
    {
        var source = view.Own ?? view.Effective;
        var model = new NotificationRuleFormViewModel
        {
            Mode = view.Scope == NotificationProfileScope.Global ? NotificationRuleMode.Override : view.Mode,
            ReminderDays = string.Join(",", source.ReminderDays),
            NotifyOnExpiry = source.NotifyOnExpiry,
            NotifyOnRenewal = source.NotifyOnRenewal,
            NotifyOnRevocation = source.NotifyOnRevocation,
            NotifyOwner = source.NotifyOwner,
            NotifySecondary = source.NotifySecondary,
            NotifyServiceOwner = source.NotifyServiceOwner,
            NotifyOperations = source.NotifyOperations,
            EscalationDays = source.EscalationDays,
            ExtraRecipients = source.ExtraRecipients,
            OperationsRecipients = view.Scope == NotificationProfileScope.Global ? source.OperationsRecipients : null,
            ConcurrencyStamp = view.Own?.ConcurrencyStamp
        };
        return model.WithDisplay(view, canEdit);
    }

    /// <summary>Felterne, der kun vises (fyldes igen, når formularen vises efter en fejl).</summary>
    public static NotificationRuleFormViewModel WithDisplay(this NotificationRuleFormViewModel model, NotificationRuleViewDto view, bool canEdit)
    {
        model.IsGlobal = view.Scope == NotificationProfileScope.Global;
        model.CanEdit = canEdit;
        model.InheritedFrom = view.Inherited?.Scope switch
        {
            NotificationProfileScope.Service => "servicens regel",
            NotificationProfileScope.Global => "standarden for alle nøgler",
            _ => null
        };
        model.InheritedSummary = view.Inherited is null ? null : Summary(view.Inherited);
        model.OperationsText = view.OperationsRecipients.Count == 0 ? null : string.Join(", ", view.OperationsRecipients);
        return model;
    }

    public static SaveNotificationRuleDto ToSaveNotificationRuleDto(this NotificationRuleFormViewModel model) => new()
    {
        Mode = model.Mode,
        ReminderDays = model.ReminderDays,
        NotifyOnExpiry = model.NotifyOnExpiry,
        NotifyOnRenewal = model.NotifyOnRenewal,
        NotifyOnRevocation = model.NotifyOnRevocation,
        NotifyOwner = model.NotifyOwner,
        NotifySecondary = model.NotifySecondary,
        NotifyServiceOwner = model.NotifyServiceOwner,
        NotifyOperations = model.NotifyOperations,
        EscalationDays = model.EscalationDays,
        ExtraRecipients = model.ExtraRecipients,
        OperationsRecipients = model.OperationsRecipients
    };

    /// <summary>En regel i én sætning, fx "Slået fra" eller "30, 14, 7 og 1 dage før og ved udløb til nøglens ejer og serviceansvarlig".</summary>
    public static string Summary(NotificationProfileDto profile)
    {
        if (!profile.Enabled)
        {
            return "Slået fra: ingen mails om nøglerne.";
        }

        List<string> when = [];
        if (profile.ReminderDays.Count > 0)
        {
            when.Add($"{JoinDanish(profile.ReminderDays.Select(x => x.ToString()))} dage før");
        }

        if (profile.NotifyOnExpiry)
        {
            when.Add("ved udløb");
        }

        List<string> who = [];
        if (profile.NotifyOwner) who.Add("nøglens ejer");
        if (profile.NotifySecondary) who.Add("sekundær ansvarlig");
        if (profile.NotifyServiceOwner) who.Add("serviceansvarlig");
        if (profile.NotifyOperations) who.Add("driftsteamet");
        if (!string.IsNullOrWhiteSpace(profile.ExtraRecipients)) who.Add("ekstra modtagere");

        var reminders = when.Count == 0 ? "Ingen påmindelser" : $"Påmindelser {JoinDanish(when)}";
        var recipients = who.Count == 0 ? "serviceansvarlig eller driftsteamet" : JoinDanish(who);
        var escalation = profile.EscalationDays is { } days ? $" Eskalering fra {days} dage før." : string.Empty;
        return $"{reminders} til {recipients}.{escalation}";
    }

    /// <summary>Teksten for regeltilstanden.</summary>
    public static string ModeText(NotificationRuleMode mode) => mode.GetDisplayName();

    private static string JoinDanish(IEnumerable<string> items)
    {
        var list = items.ToList();
        return list.Count <= 1 ? string.Join(string.Empty, list) : $"{string.Join(", ", list[..^1])} og {list[^1]}";
    }
}
