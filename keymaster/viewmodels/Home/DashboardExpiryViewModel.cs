namespace keymaster.ViewModels.Home;

/// <summary>En nøgle i Kommende udløb.</summary>
public class DashboardExpiryViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }

    /// <summary>Fx "om 5 dage" eller "inden for et døgn".</summary>
    public string DaysText { get; set; } = string.Empty;

    public string Tone { get; set; } = "blue";
}
