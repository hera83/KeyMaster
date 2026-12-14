namespace keymaster.ViewModels.ApiKeys;

/// <summary>Ét trin i nøglens påmindelser.</summary>
public class KeyMailStepViewModel
{
    public string Label { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public bool Escalated { get; set; }
    public string RecipientsText { get; set; } = string.Empty;
}
