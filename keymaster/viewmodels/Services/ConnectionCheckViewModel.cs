namespace keymaster.ViewModels.Services;

/// <summary>Én kontrol i testen, fx Master Key eller Nøgleliste.</summary>
public class ConnectionCheckViewModel
{
    public string Name { get; set; } = string.Empty;
    public string ResultText { get; set; } = string.Empty;
    public string Tone { get; set; } = "gray";
    public string? Detail { get; set; }
}
