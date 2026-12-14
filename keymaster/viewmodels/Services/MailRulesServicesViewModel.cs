using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Services;

/// <summary>Siden Mailregler for en service: regeltilstand og regel for alle servicens nøgler.</summary>
public class MailRulesServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public NotificationRuleFormViewModel Form { get; set; } = new();
    public bool IsArchived { get; set; }
}
