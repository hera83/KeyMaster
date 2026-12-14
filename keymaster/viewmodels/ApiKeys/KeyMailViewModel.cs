namespace keymaster.ViewModels.ApiKeys;

/// <summary>En mail om nøglen i mailkøen.</summary>
public class KeyMailViewModel
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string TypeText { get; set; } = string.Empty;
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public DateTime DueAt { get; set; }
    public DateTime? SentAt { get; set; }
}
