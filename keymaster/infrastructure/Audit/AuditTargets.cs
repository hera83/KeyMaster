namespace keymaster.Infrastructure.Audit;

/// <summary>Objekttyperne i revisionsloggen. Teksten vises i kolonnen Objekt.</summary>
public static class AuditTargets
{
    public const string User = "Bruger";
    public const string AllowedDestination = "Tilladt destination";
    public const string Service = "Service";
    public const string ApiKey = "API-nøgle";
    public const string Consumer = "Forbruger";
}
