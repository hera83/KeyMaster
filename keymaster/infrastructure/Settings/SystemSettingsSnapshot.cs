using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using keymaster.Data.Models;
using keymaster.Infrastructure.Time;

namespace keymaster.Infrastructure.Settings;

/// <summary>
/// Systemindstillingerne på et tidspunkt: standarderne fra appsettings med de gemte værdier ovenpå. Uforanderlig, så den kan
/// deles mellem tråde. Hentes altid gennem <see cref="SystemSettingsProvider.Current"/>.
/// </summary>
public sealed class SystemSettingsSnapshot
{
    private readonly Dictionary<string, string> values;

    private SystemSettingsSnapshot(Dictionary<string, string> values, IReadOnlyDictionary<string, string> defaults)
    {
        this.values = values;
        Defaults = defaults;
        DisplayTimeZone.TryFind(values[SystemSettingKeys.TimeZone], out var zone);
        TimeZone = zone ?? TimeZoneInfo.Utc;
    }

    /// <summary>
    /// Bygger indstillingerne. Gemte værdier, der ikke (længere) er gyldige, og ukendte nøgler ignoreres, og invalid får nøglen.
    /// </summary>
    public static SystemSettingsSnapshot Create(
        IReadOnlyDictionary<string, string> defaults,
        IReadOnlyDictionary<string, string> stored,
        Action<string>? invalid = null)
    {
        Dictionary<string, string> values = new(defaults, StringComparer.Ordinal);
        foreach (var (key, value) in stored)
        {
            if (!SystemSettingCatalog.IsKnown(key))
            {
                continue;
            }

            var normalized = SystemSettingCatalog.Normalize(SystemSettingCatalog.Get(key), value, out _);
            if (normalized is null)
            {
                invalid?.Invoke(key);
                continue;
            }

            values[key] = normalized;
        }

        return new SystemSettingsSnapshot(values, defaults);
    }

    public IReadOnlyDictionary<string, string> Defaults { get; }

    public string Get(string key) => values[key];

    /// <summary>Er værdien ændret fra standarden i appsettings?</summary>
    public bool IsChanged(string key) => !string.Equals(values[key], Defaults[key], StringComparison.Ordinal);

    public string InstanceName => Get(SystemSettingKeys.InstanceName);

    public TimeZoneInfo TimeZone { get; }

    public string TimeZoneId => Get(SystemSettingKeys.TimeZone);

    /// <summary>KeyMasters adresse uden / til sidst, eller null.</summary>
    public string? BaseUrl => Get(SystemSettingKeys.BaseUrl) is { Length: > 0 } url ? url : null;

    public string DefaultTheme => Get(SystemSettingKeys.DefaultTheme);

    public int DashboardExpiryWindowDays => Int(SystemSettingKeys.DashboardExpiryWindowDays);

    /// <summary>Klokkeslættet i KeyMasters tidszone, påmindelser om udløb sendes på.</summary>
    public TimeOnly ReminderTime => new(Int(SystemSettingKeys.ReminderHour), 0);

    public int SyncIntervalSeconds => Int(SystemSettingKeys.SyncIntervalSeconds);

    public int DefaultIntervalSeconds(MonitorCheckKind kind) => Int(SystemSettingKeys.MonitorInterval(kind));

    public int RawRetentionDays => Int(SystemSettingKeys.RawRetentionDays);
    public int AggregateRetentionDays => Int(SystemSettingKeys.AggregateRetentionDays);
    public int AuditRetentionDays => Int(SystemSettingKeys.AuditRetentionDays);
    public int MailRetentionDays => Int(SystemSettingKeys.MailRetentionDays);
    public int HistoryRetentionDays => Int(SystemSettingKeys.HistoryRetentionDays);

    public bool RequireMfaForPrivilegedRoles => Get(SystemSettingKeys.RequireMfa) == "true";
    public int ReauthenticationMinutes => Int(SystemSettingKeys.ReauthenticationMinutes);
    public int SessionHours => Int(SystemSettingKeys.SessionHours);
    public bool RequireAllowlistForPublicAddresses => Get(SystemSettingKeys.RequireAllowlistForPublicAddresses) == "true";

    /// <summary>
    /// Et fingeraftryk af værdierne, som siden blev vist med. Er det ændret, når siden gemmes, har en anden ændret
    /// indstillingerne imens.
    /// </summary>
    public string Fingerprint(IEnumerable<string> keys)
    {
        var text = string.Join("\n", keys.Order(StringComparer.Ordinal).Select(x => $"{x}={values[x]}"));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];
    }

    public bool HasSameValues(SystemSettingsSnapshot other) =>
        values.Count == other.values.Count && values.All(x => other.values.TryGetValue(x.Key, out var value) && value == x.Value);

    private int Int(string key) => int.Parse(values[key], NumberStyles.Integer, CultureInfo.InvariantCulture);
}
