namespace keymaster.ViewModels.Security;

public class SecretKeyUsageViewModel
{
    public string KeyId { get; set; } = string.Empty;
    public int Count { get; set; }

    /// <summary>Aktuel, Tidligere eller Ikke indlæst.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Badge-farven: green, amber eller red.</summary>
    public string Tone { get; set; } = "gray";
}
