namespace keymaster.Infrastructure.Audit;

/// <summary>
/// Handlingerne i revisionsloggen: en fast kode (gemmes) og en dansk tekst (vises).
/// Nye handlinger tilføjes her i det step, der laver funktionen.
/// </summary>
public static class AuditActions
{
    public const string Login = "account.login";
    public const string Logout = "account.logout";
    public const string PasswordChanged = "account.password_changed";
    public const string MfaEnabled = "account.mfa_enabled";
    public const string MfaDisabled = "account.mfa_disabled";
    public const string RecoveryCodesRegenerated = "account.recovery_codes_regenerated";
    public const string RecoveryCodeUsed = "account.recovery_code_used";
    public const string Reauthenticated = "account.reauthenticated";

    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserPasswordReset = "user.password_reset";
    public const string UserDeleted = "user.deleted";
    public const string UserMfaReset = "user.mfa_reset";

    public const string DestinationCreated = "destination.created";
    public const string DestinationUpdated = "destination.updated";
    public const string DestinationDeleted = "destination.deleted";

    public const string ServiceRegistered = "service.registered";
    public const string ServiceUpdated = "service.updated";
    public const string ServiceArchived = "service.archived";
    public const string ServiceRestored = "service.restored";
    public const string ServicePaused = "service.paused";
    public const string ServiceResumed = "service.resumed";
    public const string ServiceMasterKeyReplaced = "service.master_key_replaced";
    public const string ServiceMonitorKeyChanged = "service.monitor_key_changed";
    public const string UserServiceAccessChanged = "user.service_access_changed";
    public const string ServiceMasterKeyTested = "service.master_key_tested";
    public const string ServiceActivated = "service.activated";
    public const string ServiceKeysSynced = "service.keys_synced";
    public const string ServiceKeysSyncFailed = "service.keys_sync_failed";

    private static readonly Dictionary<string, string> Names = new()
    {
        [Login] = "Login",
        [Logout] = "Log ud",
        [PasswordChanged] = "Adgangskode skiftet",
        [MfaEnabled] = "Totrinsbekræftelse slået til",
        [MfaDisabled] = "Totrinsbekræftelse slået fra",
        [RecoveryCodesRegenerated] = "Nye gendannelseskoder",
        [RecoveryCodeUsed] = "Gendannelseskode brugt",
        [Reauthenticated] = "Identitet bekræftet",
        [UserCreated] = "Bruger oprettet",
        [UserUpdated] = "Bruger rettet",
        [UserPasswordReset] = "Ny adgangskode sat",
        [UserDeleted] = "Bruger slettet",
        [UserMfaReset] = "Totrinsbekræftelse nulstillet",
        [DestinationCreated] = "Tilladt destination oprettet",
        [DestinationUpdated] = "Tilladt destination rettet",
        [DestinationDeleted] = "Tilladt destination slettet",
        [ServiceRegistered] = "Service registreret",
        [ServiceUpdated] = "Service rettet",
        [ServiceArchived] = "Service arkiveret",
        [ServiceRestored] = "Service gendannet",
        [ServicePaused] = "Service pauset",
        [ServiceResumed] = "Service genoptaget",
        [ServiceMasterKeyReplaced] = "Master Key skiftet",
        [ServiceMonitorKeyChanged] = "Overvågningsnøgle ændret",
        [UserServiceAccessChanged] = "Adgang til services ændret",
        [ServiceMasterKeyTested] = "Master Key testet",
        [ServiceActivated] = "Service aktiveret",
        [ServiceKeysSynced] = "Nøgler synkroniseret",
        [ServiceKeysSyncFailed] = "Planlagt synkronisering fejlede"
    };

    /// <summary>Alle handlinger med deres tekst, sorteret efter teksten (til filteret).</summary>
    public static IReadOnlyList<(string Code, string Name)> All { get; } =
        [.. Names.Select(x => (x.Key, x.Value)).OrderBy(x => x.Value, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("da-DK"), false))];

    public static string DisplayName(string code) => Names.GetValueOrDefault(code, code);
}
