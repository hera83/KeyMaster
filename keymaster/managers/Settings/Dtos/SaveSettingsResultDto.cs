namespace keymaster.Managers.Settings.Dtos;

public class SaveSettingsResultDto
{
    public SaveSettingsResult Result { get; set; }

    /// <summary>Fejltekster pr. indstilling (nøglen fra SystemSettingKeys).</summary>
    public Dictionary<string, string> Errors { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Ændringerne som "Felt: før → efter", som de står i revisionsloggen.</summary>
    public string? Changes { get; set; }
}
