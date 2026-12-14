using keymaster.Data.Models;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Policies for rollerne. Fallback-policyen (logget ind) giver læseadgang, så Læseadgang har ingen egen policy.
/// Registreres i Program.cs med rollerne i <see cref="Roles"/>.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Kun Administrator: brugere, indstillinger, SMTP, services, Master Keys og revisionslog.</summary>
    public const string AdminOnly = "AdminOnly";

    /// <summary>Administrator og API-administrator: nøgler, forbrugere og nøglernes mailregler.</summary>
    public const string KeyManagement = "KeyManagement";

    /// <summary>Administrator og Drift: overvågning, hændelser, vedligeholdelse og genforsøg af mails.</summary>
    public const string Operations = "Operations";

    /// <summary>Rollerne, hver policy lukker ind, som rolle-claim-værdier.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
    {
        [AdminOnly] = [nameof(UserRole.Administrator)],
        [KeyManagement] = [nameof(UserRole.Administrator), nameof(UserRole.ApiAdministrator)],
        [Operations] = [nameof(UserRole.Administrator), nameof(UserRole.Operations)]
    };
}
