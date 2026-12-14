namespace keymaster.ViewModels.Audit;

/// <summary>En valgmulighed i et filter.</summary>
public class AuditOptionViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public bool Selected { get; set; }
}
