using keymaster.Infrastructure.Authentication;

namespace keymaster.Infrastructure.Navigation;

/// <summary>
/// Sidebarens menu. Et punkt tilføjes i det step, der laver funktionen, og vises kun for brugere, der opfylder punktets policy.
/// Sektioner uden synlige punkter vises ikke.
/// </summary>
public static class NavigationMenu
{
    public static readonly NavigationSection[] Sections =
    [
        new("Arbejdsområde",
        [
            new("Dashboard", "Home", "Index", "home", null, ["Home"]),
            new("Services", "Services", "Index", "server", null, ["Services"]),
            new("API-nøgler", "ApiKeys", "Index", "key", null, ["ApiKeys"]),
            new("Forbrugere", "Consumers", "Index", "user", null, ["Consumers"]),
            new("Rettigheder", "Permissions", "Index", "shield", null, ["Permissions"])
        ]),
        new("Drift",
        [
            new("Overvågning", "Monitoring", "Index", "activity", null, ["Monitoring"]),
            new("Alarmer", "Alarms", "Index", "alert", null, ["Alarms", "AlarmRules", "Maintenance"]),
            new("Notifikationer", "NotificationRules", "Index", "bell", AuthorizationPolicies.Operations, ["NotificationRules", "Notifications", "EmailTemplates"])
        ]),
        new("System",
        [
            new("Revisionslog", "Audit", "Index", "history", AuthorizationPolicies.AdminOnly, ["Audit"]),
            new("Dokumentation", "Documentation", "Index", "book", null, ["Documentation"]),
            new("Brugere", "Users", "Index", "users", AuthorizationPolicies.AdminOnly, ["Users"]),
            new("Administration", "AllowedDestinations", "Index", "settings", AuthorizationPolicies.AdminOnly, ["AllowedDestinations", "SmtpSettings"])
        ])
    ];
}
