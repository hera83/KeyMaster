using keymaster.Extensions;
using keymaster.Repositories.NotificationProfiles.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Managers.Notifications;

/// <summary>
/// Modtagerne af mails om en nøgle. Rene funktioner, så reglerne kan testes alene.
/// <list type="bullet">
/// <item>Ejer: nøglens ejer, ellers forbrugerens primære e-mail. Sekundær: nøglens sekundære, ellers forbrugerens.</item>
/// <item>Serviceansvarlig: servicens ansvarlige. Driftsteam: driftsteamets adresser fra den globale regel.</item>
/// <item>De valgte modtagere og de ekstra modtagere får alle mails efter reglen.</item>
/// <item>Eskalering: fra reglens antal dage før udløb og ved udløb får serviceansvarlig og driftsteam også mailen.</item>
/// <item>Fejler synkroniseringen, får driftsteamet også påmindelserne, fordi udløbet kun er det sidst kendte.</item>
/// <item>Findes ingen af de valgte, går mailen til den serviceansvarlige og ellers til driftsteamet, så den ikke forsvinder.</item>
/// </list>
/// Dubletter fjernes uden forskel på store og små bogstaver (A15).
/// </summary>
public static class NotificationRecipients
{
    public static List<string> ForKey(
        NotificationProfileDto rule,
        KeyNotificationTargetDto key,
        IReadOnlyCollection<string> operations,
        bool escalate)
    {
        List<string> recipients = [];
        if (rule.NotifyOwner)
        {
            AddFirst(recipients, key.OwnerEmail, key.ConsumerPrimaryEmail);
        }

        if (rule.NotifySecondary)
        {
            AddFirst(recipients, key.SecondaryEmail, key.ConsumerSecondaryEmail);
        }

        if (rule.NotifyServiceOwner || escalate)
        {
            AddFirst(recipients, key.ServiceOwnerEmail);
        }

        if (rule.NotifyOperations || escalate)
        {
            recipients.AddRange(operations);
        }

        recipients.AddRange(EmailListHelper.Parse(rule.ExtraRecipients ?? string.Empty).Valid);

        if (recipients.Count == 0)
        {
            if (!string.IsNullOrWhiteSpace(key.ServiceOwnerEmail))
            {
                recipients.Add(key.ServiceOwnerEmail);
            }
            else
            {
                recipients.AddRange(operations);
            }
        }

        return Distinct(recipients);
    }

    /// <summary>Om et trin er eskaleret: ved udløb og fra reglens antal dage før udløb. Null: ingen eskalering ud over ved udløb.</summary>
    public static bool IsEscalated(NotificationProfileDto rule, ExpiryStep step) =>
        step.IsExpiry || (rule.EscalationDays is { } days && step.DaysBefore <= days);

    /// <summary>
    /// Modtagerne af en mail om en hændelse: alarmreglens modtagere, ellers servicens ansvarlige og driftsteamet. KeyMasters egne
    /// hændelser (uden service) går til driftsteamet.
    /// </summary>
    public static List<string> ForIncident(string? ruleRecipients, string? serviceOwnerEmail, IReadOnlyCollection<string> operations)
    {
        var fromRule = EmailListHelper.Parse(ruleRecipients ?? string.Empty).Valid;
        if (fromRule.Count > 0)
        {
            return Distinct(fromRule);
        }

        List<string> recipients = [];
        AddFirst(recipients, serviceOwnerEmail);
        recipients.AddRange(operations);
        return Distinct(recipients);
    }

    /// <summary>Gyldige adresser uden dubletter (uden forskel på store og små bogstaver), i den rækkefølge de kom.</summary>
    public static List<string> Distinct(IEnumerable<string> recipients) =>
        EmailListHelper.Parse(string.Join("\n", recipients)).Valid;

    private static void AddFirst(List<string> recipients, params string?[] candidates)
    {
        var first = candidates.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        if (first is not null)
        {
            recipients.Add(first.Trim());
        }
    }
}
