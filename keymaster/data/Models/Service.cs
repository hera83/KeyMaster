namespace keymaster.Data.Models;

/// <summary>
/// En registreret service med KeyController og evt. REST og MCP. Arkivering sletter intet: rækken, nøglerne og historikken bevares.
/// Navn + miljø er unikt blandt services, der ikke er arkiveret.
/// </summary>
public class Service : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public ServiceEnvironment Environment { get; set; }
    public string? Group { get; set; }
    public string? Description { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? Version { get; set; }
    public ServiceProjectType ProjectType { get; set; } = ServiceProjectType.Other;
    public string? BaseUrl { get; set; }

    /// <summary>OpenAPI-dokumentet (fx /api/openapi/v1.json). Bruges af dokumentationen i step 16.</summary>
    public string? OpenApiUrl { get; set; }
    public ServiceStatus Status { get; set; } = ServiceStatus.Draft;

    /// <summary>Første gang Master Key blev testet (step 08). En gendannet service uden det tidspunkt bliver Kladde igen.</summary>
    public DateTime? ActivatedAt { get; set; }

    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedReason { get; set; }

    /// <summary>KeyController-kontraktens version (fx standard-v1). Bestemmer, hvad KeyMaster kan gøre med servicens nøgler.</summary>
    public string ContractVersion { get; set; } = "standard-v1";

    /// <summary>Seneste vellykkede synkronisering af nøglerne (step 08).</summary>
    public DateTime? KeysSyncedAt { get; set; }

    /// <summary>Seneste forsøg på synkronisering, uanset udfald. Bruges til at finde services, der skal synkroniseres.</summary>
    public DateTime? KeysSyncAttemptedAt { get; set; }

    /// <summary>Seneste synkronisering fejlede, så kopien af nøglerne kan være forældet. Intet er slettet.</summary>
    public bool KeysStale { get; set; }

    /// <summary>Antal synkroniseringer i træk, der er fejlet. Bruges af alarmen Synkronisering fejler.</summary>
    public int KeysSyncFailures { get; set; }

    /// <summary>Antal synkroniseringer i træk, der er lykkedes. Bruges til raskmelding af alarmen.</summary>
    public int KeysSyncSuccesses { get; set; }

    /// <summary>Seneste test af Master Key mod KeyController.</summary>
    public DateTime? KeyControllerTestedAt { get; set; }

    /// <summary>Udfaldet af seneste test (navnet på KeyControllerOutcome).</summary>
    public string? KeyControllerTestOutcome { get; set; }

    /// <summary>Beskeden fra seneste test, redigeret.</summary>
    public string? KeyControllerTestMessage { get; set; }

    public int? KeyControllerTestStatusCode { get; set; }
    public long? KeyControllerTestDurationMs { get; set; }
    public int? KeyControllerTestKeyCount { get; set; }

    /// <summary>Skiftes ved hver ændring af servicen. Formularen sender den med, så to samtidige rettelser ikke overskriver hinanden.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public List<ServiceEndpoint> Endpoints { get; set; } = [];
    public List<ServiceCredential> Credentials { get; set; } = [];
}
