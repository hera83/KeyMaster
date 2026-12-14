using System.Text.Json;
using keymaster.Data.Models;

namespace keymaster.Infrastructure.Settings;

/// <summary>Nøglerne i tabellen SystemSettings. De gemmes i databasen, så navnene må ikke ændres.</summary>
public static class SystemSettingKeys
{
    public const string InstanceName = "general.instance_name";
    public const string TimeZone = "general.time_zone";
    public const string BaseUrl = "general.base_url";
    public const string DefaultTheme = "general.default_theme";
    public const string DashboardExpiryWindowDays = "dashboard.expiry_window_days";
    public const string ReminderHour = "notifications.reminder_hour";
    public const string SyncIntervalSeconds = "sync.interval_seconds";

    public const string RawRetentionDays = "retention.raw_days";
    public const string AggregateRetentionDays = "retention.aggregate_days";
    public const string AuditRetentionDays = "retention.audit_days";
    public const string MailRetentionDays = "retention.mail_days";
    public const string HistoryRetentionDays = "retention.history_days";

    public const string RequireMfa = "security.require_mfa";
    public const string ReauthenticationMinutes = "security.reauthentication_minutes";
    public const string SessionHours = "security.session_hours";
    public const string RequireAllowlistForPublicAddresses = "outbound.require_allowlist_public";

    /// <summary>
    /// Intern markør (ingen definition og ikke på nogen side): SHA-256 af brugernavn og kode fra den seneste nødnulstilling af
    /// totrin, så samme konfiguration ikke nulstiller igen ved næste opstart.
    /// </summary>
    public const string EmergencyMfaReset = "emergency.mfa_reset";

    /// <summary>Standardintervallet for nye kontroller af slagsen, fx monitoring.interval.key_controller.</summary>
    public static string MonitorInterval(MonitorCheckKind kind) =>
        "monitoring.interval." + JsonNamingPolicy.SnakeCaseLower.ConvertName(kind.ToString());
}
