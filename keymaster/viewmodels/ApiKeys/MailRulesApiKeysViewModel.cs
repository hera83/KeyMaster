using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>
/// Siden Mailregler for en nøgle: regeltilstand og regel, de planlagte påmindelser med modtagere og nøglens seneste mails.
/// </summary>
public class MailRulesApiKeysViewModel
{
    public Guid Id { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string ServiceText { get; set; } = string.Empty;
    public string ExpiryText { get; set; } = string.Empty;
    public NotificationRuleFormViewModel Form { get; set; } = new();

    /// <summary>Hvilken regel der gælder lige nu, fx "Servicens regel".</summary>
    public string RuleText { get; set; } = string.Empty;

    /// <summary>Hvorfor nøglen ikke får påmindelser, eller null.</summary>
    public string? NoRemindersReason { get; set; }

    /// <summary>Synkroniseringen fejler, så udløbet er det sidst kendte.</summary>
    public bool KeysStale { get; set; }

    /// <summary>Nøglen er fjernet eller tilbagekaldt, så reglen kan ikke ændres.</summary>
    public bool IsClosed { get; set; }

    public List<KeyMailStepViewModel> Steps { get; set; } = [];
    public List<KeyMailViewModel> Mails { get; set; } = [];

    /// <summary>Brugeren kan åbne mails i mailkøen (Drift og Administrator).</summary>
    public bool CanOpenMails { get; set; }
}
