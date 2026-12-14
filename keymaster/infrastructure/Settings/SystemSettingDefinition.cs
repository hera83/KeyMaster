namespace keymaster.Infrastructure.Settings;

/// <summary>
/// En systemindstilling: nøglen i SystemSettings, navnet på siden og i revisionsloggen, typen og standarden. Standarden er
/// værdien i appsettings (ConfigKey), og uden den Fallback.
/// </summary>
public sealed record SystemSettingDefinition(
    string Key,
    string DisplayName,
    SystemSettingType Type,
    string ConfigKey,
    string Fallback,
    int Min = 0,
    int Max = 0,
    int MaxLength = 0,
    string? Unit = null,
    IReadOnlyList<(string Value, string Name)>? Choices = null);
