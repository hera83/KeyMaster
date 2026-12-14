using System.Globalization;
using keymaster.Infrastructure.Settings;
using keymaster.Managers.Monitoring;
using keymaster.Managers.Settings.Dtos;

namespace keymaster.ViewModels.Shared;

/// <summary>Felterne til siderne Generelt og Sikkerhed ud fra SystemSettingCatalog, med sektioner og hjælpetekster.</summary>
public static class SettingFieldViewModelMapper
{
    public const string SystemSection = "Systemindstillinger";
    public const string DashboardSection = "Dashboard og påmindelser";
    public const string MonitoringSection = "Synkronisering og overvågning";
    public const string RetentionSection = "Opbevaringstid";
    public const string LoginSection = "Login og sessioner";
    public const string OutboundSection = "Udgående kald";

    private static readonly HashSet<string> MonitorIntervalKeys = MonitorDefaults.Kinds.Select(SystemSettingKeys.MonitorInterval).ToHashSet(StringComparer.Ordinal);

    /// <summary>Felterne med de gemte værdier, eller de indsendte, når formularen vises igen.</summary>
    public static List<SettingFieldViewModel> ToSettingFields(this SettingsDto dto, IReadOnlyDictionary<string, string?>? posted = null) =>
        dto.Keys.Select(key =>
        {
            var definition = SystemSettingCatalog.Get(key);
            var value = posted is not null ? posted.GetValueOrDefault(key) : dto.Values[key];
            return new SettingFieldViewModel
            {
                Key = key,
                Value = value,
                Label = Label(key, definition),
                Section = Section(key),
                Help = Help(key),
                Type = definition.Type,
                Options = Options(key, definition, value ?? dto.Values[key]),
                Min = definition.Min,
                Max = definition.Max,
                MaxLength = definition.MaxLength,
                Unit = definition.Unit,
                Placeholder = key == SystemSettingKeys.BaseUrl ? "https://keymaster.example.com" : null,
                DefaultDisplay = SystemSettingCatalog.Display(definition, dto.Defaults[key]),
                IsChanged = !string.Equals(dto.Values[key], dto.Defaults[key], StringComparison.Ordinal)
            };
        }).ToList();

    /// <summary>De indsendte værdier pr. nøgle. Ukendte og dobbelte nøgler ignoreres af manageren.</summary>
    public static Dictionary<string, string?> ToSettingValues(this IEnumerable<SettingFieldViewModel> fields)
    {
        Dictionary<string, string?> values = new(StringComparer.Ordinal);
        foreach (var field in fields.Where(x => !string.IsNullOrEmpty(x.Key)))
        {
            values.TryAdd(field.Key, field.Value);
        }

        return values;
    }

    private static string Label(string key, SystemSettingDefinition definition) =>
        MonitorIntervalKeys.Contains(key) ? definition.DisplayName.Replace("Standardinterval for ", string.Empty, StringComparison.Ordinal) : definition.DisplayName;

    private static string Section(string key) => key switch
    {
        SystemSettingKeys.InstanceName or SystemSettingKeys.TimeZone or SystemSettingKeys.BaseUrl or SystemSettingKeys.DefaultTheme => SystemSection,
        SystemSettingKeys.DashboardExpiryWindowDays or SystemSettingKeys.ReminderHour => DashboardSection,
        SystemSettingKeys.RequireMfa or SystemSettingKeys.ReauthenticationMinutes or SystemSettingKeys.SessionHours => LoginSection,
        SystemSettingKeys.RequireAllowlistForPublicAddresses => OutboundSection,
        SystemSettingKeys.RawRetentionDays or SystemSettingKeys.AggregateRetentionDays or SystemSettingKeys.AuditRetentionDays or
            SystemSettingKeys.MailRetentionDays or SystemSettingKeys.HistoryRetentionDays => RetentionSection,
        _ => MonitoringSection
    };

    private static string? Help(string key) => key switch
    {
        SystemSettingKeys.InstanceName => "Vises i menuen, i fanens titel og som {{appName}} i mails.",
        SystemSettingKeys.TimeZone => "Alle tidspunkter vises i denne tidszone, og påmindelser sendes efter den. Data gemmes altid i UTC.",
        SystemSettingKeys.BaseUrl => "Bruges til links i mails. Tomt felt: mails har ingen links.",
        SystemSettingKeys.DefaultTheme => "Gælder brugere, der ikke selv har valgt tema i topbaren.",
        SystemSettingKeys.DashboardExpiryWindowDays => "Hvor langt frem dashboardet viser nøgler, der udløber, når filteret ikke er sat.",
        SystemSettingKeys.ReminderHour => "Påmindelser om udløb sendes på dette klokkeslæt i tidszonen ovenfor.",
        SystemSettingKeys.SyncIntervalSeconds => "Hvor ofte nøglerne på hver aktiv service hentes fra KeyController.",
        SystemSettingKeys.RawRetentionDays => "Rå målinger og timeaggregater.",
        SystemSettingKeys.AggregateRetentionDays => "Døgnaggregater (graferne for 30 dage). Mindst lige så længe som rå målinger.",
        SystemSettingKeys.AuditRetentionDays => "Linjer i revisionsloggen. Mindst 90 dage.",
        SystemSettingKeys.MailRetentionDays => "Sendte, fejlede, opgivne og annullerede mails med forsøg. Ventende mails slettes aldrig.",
        SystemSettingKeys.HistoryRetentionDays => "Synkroniseringer, løste hændelser, behandlede notifikationer og ændringer i MCP-kataloger.",
        SystemSettingKeys.RequireMfa => "Administratorer og API-administratorer skal bruge totrinsbekræftelse. Uden den tilmelder de sig ved næste login.",
        SystemSettingKeys.ReauthenticationMinutes => "Kritiske handlinger kræver et login eller en genbekræftelse inden for så mange minutter.",
        SystemSettingKeys.SessionHours => "Brugeren logges ud efter så mange timer uden aktivitet. Gælder nye logins og fornyede sessioner.",
        SystemSettingKeys.RequireAllowlistForPublicAddresses => "Alle udgående kald, også til offentlige adresser, kræver en tilladt destination.",
        _ => null
    };

    private static List<(string Value, string Name)> Options(string key, SystemSettingDefinition definition, string current)
    {
        if (key == SystemSettingKeys.ReminderHour)
        {
            return [.. Enumerable.Range(0, 24).Select(x => (x.ToString(CultureInfo.InvariantCulture), $"kl. {x:00}:00"))];
        }

        return definition.Type switch
        {
            SystemSettingType.Choice => [.. definition.Choices!],
            SystemSettingType.TimeZone => [.. SystemSettingCatalog.TimeZoneOptions(current).Select(x => (x, x))],
            _ => []
        };
    }
}
