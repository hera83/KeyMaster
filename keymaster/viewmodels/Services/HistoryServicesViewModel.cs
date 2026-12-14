namespace keymaster.ViewModels.Services;

/// <summary>Fanen Historik: hændelser, synkroniseringer og handlinger på servicen, nyeste først.</summary>
public class HistoryServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public List<ServiceHistoryItemViewModel> Entries { get; set; } = [];

    /// <summary>Administratorer kan åbne linjerne i revisionsloggen.</summary>
    public bool CanOpenAudit { get; set; }
}
