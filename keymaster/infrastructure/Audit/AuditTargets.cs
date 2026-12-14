namespace keymaster.Infrastructure.Audit;

/// <summary>Objekttyperne i revisionsloggen. Teksten vises i kolonnen Objekt.</summary>
public static class AuditTargets
{
    public const string User = "Bruger";
    public const string AllowedDestination = "Tilladt destination";
    public const string Service = "Service";
    public const string ApiKey = "API-nøgle";
    public const string Consumer = "Forbruger";
    public const string Incident = "Hændelse";
    public const string AlarmRule = "Alarmregel";
    public const string MaintenanceWindow = "Vedligeholdelsesvindue";
    public const string SmtpConfiguration = "SMTP-konfiguration";
    public const string EmailTemplate = "E-mailskabelon";
    public const string Mail = "Mail";
    public const string NotificationRule = "Mailregler";
    public const string AuditLog = "Revisionslog";
    public const string SystemSettings = "Indstillinger";
    public const string SecretStore = "Secret store";
    public const string Retention = "Opbevaringstid";
}
