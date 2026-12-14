namespace keymaster.ViewModels.ApiKeys;

/// <summary>En valgmulighed i en liste (filter eller formular).</summary>
public class OptionViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public bool Selected { get; set; }
    public bool Disabled { get; set; }
}
