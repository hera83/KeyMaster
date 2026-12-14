using System.Globalization;
using keymaster.Data.Models;
using keymaster.Infrastructure.Theme;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Monitoring;

namespace keymaster.Infrastructure.Settings;

/// <summary>
/// Alle systemindstillinger med navn, type, grænser og standard. Standarden er værdien i appsettings (ConfigKey), så en
/// installation kan sættes op uden UI'et, og en administrator kan bagefter ændre den under Administration.
/// </summary>
public static class SystemSettingCatalog
{
    public const int MaxInstanceNameLength = 60;

    /// <summary>Udløbsvinduerne på dashboardet (samme som filteret).</summary>
    public static readonly IReadOnlyList<(string Value, string Name)> ExpiryWindows =
        [("7", "7 dage"), ("14", "14 dage"), ("30", "30 dage"), ("60", "60 dage"), ("90", "90 dage")];

    public static readonly IReadOnlyList<(string Value, string Name)> Themes =
        [(ThemePreference.System, "Følg systemet"), (ThemePreference.Light, "Lyst"), (ThemePreference.Dark, "Mørkt")];

    /// <summary>Tidszonerne på siden Generelt (IANA-navne). Den aktuelle værdi vises altid, også når den ikke står her.</summary>
    public static readonly IReadOnlyList<string> CommonTimeZones =
    [
        "Europe/Copenhagen", "UTC", "Atlantic/Faroe", "America/Nuuk", "Europe/Stockholm", "Europe/Oslo", "Europe/Helsinki",
        "Europe/Berlin", "Europe/Amsterdam", "Europe/Paris", "Europe/London", "Atlantic/Reykjavik", "America/New_York",
        "America/Chicago", "America/Los_Angeles", "Asia/Tokyo", "Asia/Singapore", "Australia/Sydney"
    ];

    public static readonly IReadOnlyList<SystemSettingDefinition> All = Build();

    private static readonly Dictionary<string, SystemSettingDefinition> ByKey = All.ToDictionary(x => x.Key, StringComparer.Ordinal);

    /// <summary>Indstillingerne på siden Generelt, i sidens rækkefølge.</summary>
    public static readonly IReadOnlyList<string> GeneralKeys =
    [
        SystemSettingKeys.InstanceName, SystemSettingKeys.TimeZone, SystemSettingKeys.BaseUrl, SystemSettingKeys.DefaultTheme,
        SystemSettingKeys.DashboardExpiryWindowDays, SystemSettingKeys.ReminderHour, SystemSettingKeys.SyncIntervalSeconds,
        .. MonitorDefaults.Kinds.Select(SystemSettingKeys.MonitorInterval),
        SystemSettingKeys.RawRetentionDays, SystemSettingKeys.AggregateRetentionDays, SystemSettingKeys.AuditRetentionDays,
        SystemSettingKeys.MailRetentionDays, SystemSettingKeys.HistoryRetentionDays
    ];

    /// <summary>Indstillingerne på siden Sikkerhed.</summary>
    public static readonly IReadOnlyList<string> SecurityKeys =
    [
        SystemSettingKeys.RequireMfa, SystemSettingKeys.ReauthenticationMinutes, SystemSettingKeys.SessionHours,
        SystemSettingKeys.RequireAllowlistForPublicAddresses
    ];

    public static SystemSettingDefinition Get(string key) =>
        ByKey.TryGetValue(key, out var definition) ? definition : throw new ArgumentException($"Ukendt indstilling '{key}'.", nameof(key));

    public static bool IsKnown(string key) => ByKey.ContainsKey(key);

    /// <summary>Navnet på en kontrol i overvågningen, som det står på siden Generelt.</summary>
    public static string MonitorKindName(MonitorCheckKind kind) => kind switch
    {
        MonitorCheckKind.KeyController => "KeyController",
        MonitorCheckKind.RestHealth => "REST health",
        MonitorCheckKind.RestSynthetic => "REST-test",
        MonitorCheckKind.Tls => "TLS-certifikat",
        MonitorCheckKind.McpProtocol => "MCP-protokol",
        MonitorCheckKind.McpDiscovery => "MCP-katalog",
        MonitorCheckKind.McpToolTest => "MCP-tool-test",
        _ => kind.ToString()
    };

    /// <summary>Det mindste interval for en slags kontrol: over den største timeout, så timeout altid er kortere end intervallet.</summary>
    public static int MinMonitorInterval(MonitorCheckKind kind) =>
        Math.Max(MonitorDefaults.MinIntervalSeconds, MonitorDefaults.MaxTimeoutSeconds(kind) + 1);

    /// <summary>
    /// Kontrollerer og normaliserer en værdi. Returnerer den værdi, der gemmes, eller null med en fejltekst til formularen.
    /// </summary>
    public static string? Normalize(SystemSettingDefinition definition, string? input, out string? error)
    {
        error = null;
        var value = input?.Trim() ?? string.Empty;
        switch (definition.Type)
        {
            case SystemSettingType.Text:
                if (value.Length == 0)
                {
                    error = $"Skriv {definition.DisplayName.ToLowerInvariant()}.";
                    return null;
                }

                if (value.Length > definition.MaxLength)
                {
                    error = $"{definition.DisplayName} må højst være {definition.MaxLength} tegn.";
                    return null;
                }

                if (value.Any(char.IsControl))
                {
                    error = $"{definition.DisplayName} må ikke indeholde linjeskift eller kontroltegn.";
                    return null;
                }

                return value;

            case SystemSettingType.Url:
                if (value.Length == 0)
                {
                    return string.Empty;
                }

                if (value.Length > 500 || !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
                    !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
                {
                    error = $"{definition.DisplayName} skal være en http- eller https-adresse uden brugernavn, ? og #, fx https://keymaster.example.com.";
                    return null;
                }

                return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');

            case SystemSettingType.TimeZone:
                if (!DisplayTimeZone.TryFind(value, out _))
                {
                    error = $"Tidszonen '{value}' findes ikke. Brug et IANA-navn som Europe/Copenhagen eller UTC.";
                    return null;
                }

                return value;

            case SystemSettingType.Choice:
                var choice = definition.Choices!.FirstOrDefault(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));
                if (choice.Value is null)
                {
                    error = $"Vælg {definition.DisplayName.ToLowerInvariant()} på listen.";
                    return null;
                }

                return choice.Value;

            case SystemSettingType.Integer:
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ||
                    number < definition.Min || number > definition.Max)
                {
                    error = $"{definition.DisplayName} skal være et helt tal fra {definition.Min} til {definition.Max}.";
                    return null;
                }

                return number.ToString(CultureInfo.InvariantCulture);

            case SystemSettingType.Boolean:
                if (bool.TryParse(value, out var flag))
                {
                    return flag ? "true" : "false";
                }

                error = $"{definition.DisplayName} skal være til eller fra.";
                return null;

            default:
                error = $"{definition.DisplayName} kan ikke gemmes.";
                return null;
        }
    }

    /// <summary>
    /// Standarderne fra appsettings. En ugyldig værdi i appsettings giver definitionens Fallback (et tal uden for grænserne
    /// rundes til nærmeste grænse), og warn får en besked uden værdien.
    /// </summary>
    public static Dictionary<string, string> Defaults(IConfiguration configuration, Action<string>? warn = null)
    {
        Dictionary<string, string> defaults = new(StringComparer.Ordinal);
        foreach (var definition in All)
        {
            var configured = configuration[definition.ConfigKey];
            if (string.IsNullOrWhiteSpace(configured))
            {
                defaults[definition.Key] = definition.Fallback;
                continue;
            }

            var normalized = Normalize(definition, configured, out _);
            if (normalized is null && definition.Type == SystemSettingType.Integer &&
                int.TryParse(configured.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                normalized = Math.Clamp(number, definition.Min, definition.Max).ToString(CultureInfo.InvariantCulture);
            }

            if (normalized is null)
            {
                warn?.Invoke($"{definition.ConfigKey} i konfigurationen er ugyldig. Standarden {definition.Fallback} bruges.");
            }

            defaults[definition.Key] = normalized ?? definition.Fallback;
        }

        return defaults;
    }

    /// <summary>Værdien, som den vises på siden og i revisionsloggen: Ja/Nej, navnet på et valg eller tallet med enhed.</summary>
    public static string Display(SystemSettingDefinition definition, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "(tom)";
        }

        return definition.Type switch
        {
            SystemSettingType.Boolean => value == "true" ? "Ja" : "Nej",
            SystemSettingType.Integer when definition.Key == SystemSettingKeys.ReminderHour => $"kl. {value.PadLeft(2, '0')}:00",
            SystemSettingType.Choice => definition.Choices!.FirstOrDefault(x => x.Value == value).Name ?? value,
            SystemSettingType.Integer when definition.Unit is not null => $"{value} {definition.Unit}",
            _ => value
        };
    }

    /// <summary>Tidszonerne til listen på siden Generelt: de almindelige, der findes på serveren, og den aktuelle.</summary>
    public static IReadOnlyList<string> TimeZoneOptions(string current)
    {
        var options = CommonTimeZones.Where(x => DisplayTimeZone.TryFind(x, out _)).ToList();
        if (!options.Contains(current, StringComparer.Ordinal))
        {
            options.Insert(0, current);
        }

        return options;
    }

    private static List<SystemSettingDefinition> Build()
    {
        List<SystemSettingDefinition> all =
        [
            new(SystemSettingKeys.InstanceName, "Instansnavn", SystemSettingType.Text, "KeyMaster:InstanceName", "KeyMaster", MaxLength: MaxInstanceNameLength),
            new(SystemSettingKeys.TimeZone, "Tidszone", SystemSettingType.TimeZone, "KeyMaster:TimeZone", DisplayTimeZone.DefaultId),
            new(SystemSettingKeys.BaseUrl, "KeyMasters adresse", SystemSettingType.Url, "KeyMaster:BaseUrl", string.Empty),
            new(SystemSettingKeys.DefaultTheme, "Standardtema", SystemSettingType.Choice, "KeyMaster:DefaultTheme", ThemePreference.System, Choices: Themes),
            new(SystemSettingKeys.DashboardExpiryWindowDays, "Udløbsvindue på dashboardet", SystemSettingType.Choice, "Dashboard:ExpiryWindowDays", "30", Choices: ExpiryWindows),
            new(SystemSettingKeys.ReminderHour, "Tidspunkt for påmindelser", SystemSettingType.Integer, "Notifications:ReminderHour", "8", 0, 23),
            new(SystemSettingKeys.SyncIntervalSeconds, "Synkronisering af nøgler", SystemSettingType.Integer, "Sync:IntervalSeconds", "3600", 60, 86400, Unit: "sekunder")
        ];

        all.AddRange(MonitorDefaults.Kinds.Select(kind => new SystemSettingDefinition(
            SystemSettingKeys.MonitorInterval(kind), $"Standardinterval for {MonitorKindName(kind)}", SystemSettingType.Integer,
            $"Monitoring:DefaultIntervals:{kind}", MonitorDefaults.IntervalSeconds(kind).ToString(CultureInfo.InvariantCulture),
            MinMonitorInterval(kind), MonitorDefaults.MaxIntervalSeconds, Unit: "sekunder")));

        all.AddRange(
        [
            new(SystemSettingKeys.RawRetentionDays, "Rå målinger", SystemSettingType.Integer, "Monitoring:RawRetentionDays", "90", 1, 3650, Unit: "dage"),
            new(SystemSettingKeys.AggregateRetentionDays, "Aggregerede målinger", SystemSettingType.Integer, "Monitoring:AggregateRetentionDays", "365", 1, 3650, Unit: "dage"),
            new(SystemSettingKeys.AuditRetentionDays, "Revisionslog", SystemSettingType.Integer, "Retention:AuditDays", "730", 90, 3650, Unit: "dage"),
            new(SystemSettingKeys.MailRetentionDays, "Mailhistorik", SystemSettingType.Integer, "Retention:MailDays", "365", 7, 3650, Unit: "dage"),
            new(SystemSettingKeys.HistoryRetentionDays, "Driftshistorik", SystemSettingType.Integer, "Retention:HistoryDays", "365", 7, 3650, Unit: "dage"),
            new(SystemSettingKeys.RequireMfa, "Kræv totrinsbekræftelse for Administrator og API-administrator", SystemSettingType.Boolean, "Security:RequireMfaForPrivilegedRoles", "true"),
            new(SystemSettingKeys.ReauthenticationMinutes, "Genbekræftelse gælder i", SystemSettingType.Integer, "Security:ReauthenticationMinutes", "15", 1, 1440, Unit: "minutter"),
            new(SystemSettingKeys.SessionHours, "Session uden aktivitet", SystemSettingType.Integer, "Security:SessionHours", "8", 1, 24, Unit: "timer"),
            new(SystemSettingKeys.RequireAllowlistForPublicAddresses, "Kræv tilladt destination også for offentlige adresser", SystemSettingType.Boolean, "Outbound:RequireAllowlistForPublicAddresses", "false")
        ]);

        return all;
    }
}
