namespace keymaster.Managers.Settings.Dtos;

/// <summary>Indstillingerne på én side: de aktuelle værdier, standarderne fra appsettings og fingeraftrykket til konfliktkontrol.</summary>
public class SettingsDto
{
    public SettingsPage Page { get; set; }

    /// <summary>Nøglerne i sidens rækkefølge.</summary>
    public List<string> Keys { get; set; } = [];

    public Dictionary<string, string> Values { get; set; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Defaults { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Fingeraftrykket af værdierne. Sendes med formularen, så en ændring imens giver en konflikt.</summary>
    public string Stamp { get; set; } = string.Empty;
}
