using keymaster.Infrastructure.Settings;

namespace keymaster.ViewModels.Shared;

/// <summary>
/// Én systemindstilling i formularerne Generelt og Sikkerhed. Kun <see cref="Key"/> og <see cref="Value"/> sendes med formularen.
/// Resten (navn, type, valg, grænser og standard) kommer fra SystemSettingCatalog, og værdien kontrolleres af SettingsManager.
/// </summary>
public class SettingFieldViewModel
{
    public string Key { get; set; } = string.Empty;

    public string? Value { get; set; }

    public string Label { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string? Help { get; set; }
    public SystemSettingType Type { get; set; }
    public List<(string Value, string Name)> Options { get; set; } = [];
    public int Min { get; set; }
    public int Max { get; set; }
    public int MaxLength { get; set; }
    public string? Unit { get; set; }
    public string? Placeholder { get; set; }

    /// <summary>Standarden fra appsettings, som den vises.</summary>
    public string DefaultDisplay { get; set; } = string.Empty;

    /// <summary>Den gemte værdi afviger fra standarden.</summary>
    public bool IsChanged { get; set; }

    public bool IsChecked => Value == "true";
}
