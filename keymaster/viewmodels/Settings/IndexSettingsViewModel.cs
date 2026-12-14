using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Settings;

/// <summary>Administration → Generelt.</summary>
public class IndexSettingsViewModel
{
    public List<SettingFieldViewModel> Fields { get; set; } = [];

    /// <summary>Fingeraftrykket af værdierne, da siden blev vist (konfliktkontrol).</summary>
    public string Stamp { get; set; } = string.Empty;
}
