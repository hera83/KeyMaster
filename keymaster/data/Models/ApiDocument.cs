namespace keymaster.Data.Models;

/// <summary>
/// Servicens OpenAPI-dokument, som KeyMaster har hentet fra servicens OpenAPI-adresse (step 16). Én række pr. service.
/// Indholdet er redigeret for secrets og er utroværdig tekst: det vises kun som tekst og aldrig som HTML.
/// En mislykket hentning beholder det forrige dokument og gemmer kun fejlen.
/// </summary>
public class ApiDocument : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Adressen, dokumentet sidst blev hentet fra.</summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>Dokumentet (JSON) redigeret for secrets, eller null, hvis det aldrig er hentet.</summary>
    public string? Content { get; set; }

    /// <summary>SHA-256 af det hentede dokument (før redigering), så en ændring kan ses.</summary>
    public string? ContentHash { get; set; }

    public long SizeBytes { get; set; }

    /// <summary>OpenAPI- eller Swagger-versionen fra dokumentet, fx 3.1.1 eller 2.0.</summary>
    public string? SpecVersion { get; set; }

    public string? Title { get; set; }

    /// <summary>API'ets egen version (info.version).</summary>
    public string? DocumentVersion { get; set; }

    public int OperationCount { get; set; }

    /// <summary>Seneste vellykkede hentning.</summary>
    public DateTime? FetchedAt { get; set; }

    /// <summary>Hvornår indholdet sidst blev ændret (ny hash).</summary>
    public DateTime? ChangedAt { get; set; }

    /// <summary>Seneste forsøg, uanset udfald.</summary>
    public DateTime LastAttemptAt { get; set; }

    /// <summary>Fejlen fra seneste forsøg (redigeret), eller null, når det lykkedes.</summary>
    public string? LastError { get; set; }
}
