namespace keymaster.ViewModels.Home;

/// <summary>Kortet Notifikationer: mailkøen (kun for Drift og Administrator).</summary>
public class DashboardMailViewModel
{
    public bool SmtpConfigured { get; set; }
    public int Queued { get; set; }
    public int Retrying { get; set; }
    public int Failed { get; set; }
    public int DeadLetter { get; set; }
    public List<DashboardMailItemViewModel> Recent { get; set; } = [];
}
