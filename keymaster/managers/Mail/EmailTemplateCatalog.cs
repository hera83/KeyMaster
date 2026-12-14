using keymaster.Data.Models;

namespace keymaster.Managers.Mail;

/// <summary>
/// Den faste liste over variabler pr. skabelon med beskrivelse og eksempelværdi til forhåndsvisningen. Skabelonerne må kun
/// bruge disse variabler (EmailRenderer.Validate). Ingen variabel indeholder hemmeligheder, og link peger kun på en side i
/// KeyMaster (KeyMaster:BaseUrl).
/// </summary>
public static class EmailTemplateCatalog
{
    public sealed record Variable(string Name, string Description, string Sample);

    private static readonly Variable AppName = new("appName", "KeyMasters navn (instansnavnet under Administration → Generelt)", "KeyMaster");
    private static readonly Variable Link = new("link", "Link til siden i KeyMaster (kræver KeyMaster:BaseUrl)", "https://keymaster.example.com/Alarms/Details/…");
    private static readonly Variable Service = new("service", "Servicens navn", "Ordre-API");
    private static readonly Variable Environment = new("environment", "Servicens miljø", "Produktion");

    private static readonly Variable[] Incident =
    [
        new("incidentNumber", "Hændelsens nummer", "I-42"),
        new("title", "Hændelsens titel (med servicens navn)", "Ordre-API: REST fejler"),
        new("priority", "Prioritet", "Kritisk"),
        new("status", "Status", "Åben"),
        Service,
        Environment,
        new("endpoints", "Berørte endpoints", "REST health, KeyController"),
        new("occurredAt", "Hvornår hændelsen blev åbnet", "14.12.2026 09:12"),
        AppName,
        Link
    ];

    private static readonly Variable[] Key =
    [
        Service,
        Environment,
        new("keyName", "Nøglens navn", "Webshop produktion"),
        new("consumer", "Forbrugeren", "Webshop"),
        new("owner", "Den ansvarlige", "Mette Hansen"),
        new("expiryDate", "Udløbsdato", "31.12.2026"),
        new("daysRemaining", "Dage til udløb", "14"),
        new("syncNote", "Om udløbsdatoen er frisk, eller om den er den sidst kendte, fordi synkroniseringen fejler",
            "Udløbsdatoen er hentet fra servicen 14.12.2026 09:12."),
        AppName,
        Link
    ];

    private static readonly Dictionary<EmailTemplateType, Variable[]> Variables = new()
    {
        [EmailTemplateType.IncidentOpened] = Incident,
        [EmailTemplateType.IncidentEscalated] = Incident,
        [EmailTemplateType.IncidentResolved] = [.. Incident, new("resolvedAt", "Hvornår hændelsen blev løst", "14.12.2026 09:47")],
        [EmailTemplateType.KeyExpiring] = Key,
        [EmailTemplateType.KeyExpired] = Key,
        [EmailTemplateType.KeyRenewed] = Key,
        [EmailTemplateType.KeyRevoked] = Key,
        [EmailTemplateType.TestMail] =
        [
            new("recipient", "Modtageren af testmailen", "drift@example.com"),
            new("sentAt", "Hvornår testmailen blev sendt", "14.12.2026 09:12"),
            AppName,
            Link
        ]
    };

    public static IReadOnlyList<Variable> For(EmailTemplateType type) => Variables.GetValueOrDefault(type, []);

    /// <summary>Eksempelværdierne til forhåndsvisningen.</summary>
    public static Dictionary<string, string?> Samples(EmailTemplateType type) =>
        For(type).ToDictionary(x => x.Name, x => (string?)x.Sample, StringComparer.Ordinal);
}
