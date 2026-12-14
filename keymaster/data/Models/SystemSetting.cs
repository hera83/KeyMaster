namespace keymaster.Data.Models;

/// <summary>
/// En systemindstilling, som en administrator har ændret under Administration (step 17). Nøglen står i SystemSettingKeys, og
/// værdien er tekst. Uden en række gælder standarden fra appsettings. Secrets gemmes aldrig her (de ligger i secret store).
/// </summary>
public class SystemSetting : EntityBase
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
