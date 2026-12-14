using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Data.Seeds;

/// <summary>
/// Standardskabelonerne: én pr. EmailTemplateType med faste id'er. Mangler en, oprettes den. Eksisterende skabeloner ændres
/// aldrig, så administratorens tekster bevares. Variablerne står i EmailTemplateCatalog (managers/Mail).
/// </summary>
public class EmailTemplateSeeder : ISeeder
{
    public static readonly EmailTemplate[] Defaults =
    [
        Template("0193b9b0-0000-7000-8000-000000000101", EmailTemplateType.IncidentOpened,
            "[{{priority}}] {{incidentNumber}} {{title}}",
            """
            Hændelse {{incidentNumber}} er åbnet.

            {{title}}
            Service: {{service}} ({{environment}})
            Prioritet: {{priority}}
            Berørte endpoints: {{endpoints}}
            Åbnet: {{occurredAt}}

            Se hændelsen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000102", EmailTemplateType.IncidentEscalated,
            "Eskaleret: {{incidentNumber}} {{title}}",
            """
            Hændelse {{incidentNumber}} er ikke kvitteret og er eskaleret.

            {{title}}
            Service: {{service}} ({{environment}})
            Prioritet: {{priority}}
            Berørte endpoints: {{endpoints}}
            Åbnet: {{occurredAt}}

            Kvittér hændelsen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000103", EmailTemplateType.IncidentResolved,
            "Løst: {{incidentNumber}} {{title}}",
            """
            Hændelse {{incidentNumber}} er løst. {{service}} ({{environment}}) er rask igen.

            {{title}}
            Åbnet: {{occurredAt}}
            Løst: {{resolvedAt}}

            Se hændelsen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000104", EmailTemplateType.KeyExpiring,
            "Nøglen {{keyName}} udløber om {{daysRemaining}} dage",
            """
            API-nøglen {{keyName}} på {{service}} ({{environment}}) udløber {{expiryDate}}, om {{daysRemaining}} dage.

            {{syncNote}}

            Forbruger: {{consumer}}
            Ansvarlig: {{owner}}

            Forny eller rotér nøglen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000105", EmailTemplateType.KeyExpired,
            "Nøglen {{keyName}} er udløbet",
            """
            API-nøglen {{keyName}} på {{service}} ({{environment}}) udløb {{expiryDate}} og virker ikke længere.

            {{syncNote}}

            Forbruger: {{consumer}}
            Ansvarlig: {{owner}}

            Opret eller rotér nøglen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000106", EmailTemplateType.TestMail,
            "Testmail fra {{appName}}",
            """
            Dette er en testmail til {{recipient}}, sendt {{sentAt}}.

            Når du kan læse den, virker KeyMasters SMTP-forbindelse.

            Mailen er sendt af {{appName}}: {{link}}
            """),
        Template("0193b9b0-0000-7000-8000-000000000107", EmailTemplateType.KeyRenewed,
            "Nøglen {{keyName}} er fornyet",
            """
            API-nøglen {{keyName}} på {{service}} ({{environment}}) er fornyet og udløber nu {{expiryDate}}.

            Forbruger: {{consumer}}
            Ansvarlig: {{owner}}

            Se nøglen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """),
        Template("0193b9b0-0000-7000-8000-000000000108", EmailTemplateType.KeyRevoked,
            "Nøglen {{keyName}} er tilbagekaldt",
            """
            API-nøglen {{keyName}} på {{service}} ({{environment}}) er tilbagekaldt og virker ikke længere for REST og MCP.

            Forbruger: {{consumer}}
            Ansvarlig: {{owner}}

            Se nøglen i KeyMaster: {{link}}

            Mailen er sendt automatisk af {{appName}}.
            """)
    ];

    public async Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default)
    {
        var existing = await context.EmailTemplates.AsNoTracking().Select(x => x.Type).ToListAsync(cancellationToken);
        var missing = Defaults.Where(x => !existing.Contains(x.Type)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        foreach (var template in missing)
        {
            context.EmailTemplates.Add(new EmailTemplate
            {
                Id = template.Id,
                Type = template.Type,
                Subject = template.Subject,
                Body = template.Body,
                Version = 1
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static EmailTemplate Template(string id, EmailTemplateType type, string subject, string body) => new()
    {
        Id = new Guid(id),
        Type = type,
        Subject = subject,
        Body = body.ReplaceLineEndings("\n")
    };
}
