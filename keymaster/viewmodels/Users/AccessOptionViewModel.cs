namespace keymaster.ViewModels.Users;

/// <summary>En afkrydsningsboks på siden Adgang til services: et miljø eller en service.</summary>
public class AccessOptionViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public bool Selected { get; set; }
}
