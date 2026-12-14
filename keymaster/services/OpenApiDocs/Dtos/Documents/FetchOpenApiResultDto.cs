namespace keymaster.Services.OpenApiDocs.Dtos.Documents;

/// <summary>Resultatet af en hentning. Content og Document er kun sat, når Outcome er Fetched.</summary>
public class FetchOpenApiResultDto
{
    public OpenApiFetchOutcome Outcome { get; set; }

    public int? StatusCode { get; set; }

    /// <summary>Fejlen på dansk, redigeret for secrets. Tom ved succes.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Dokumentet som tekst, redigeret for secrets.</summary>
    public string? Content { get; set; }

    /// <summary>SHA-256 (hex, små bogstaver) af de hentede bytes før redigering.</summary>
    public string? Sha256 { get; set; }

    public long SizeBytes { get; set; }

    /// <summary>Dokumentet læst ud fra Content.</summary>
    public OpenApiDocumentDto? Document { get; set; }

    public TimeSpan Duration { get; set; }

    public bool Succeeded => Outcome == OpenApiFetchOutcome.Fetched;
}
