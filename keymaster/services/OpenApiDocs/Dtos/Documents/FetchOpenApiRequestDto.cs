namespace keymaster.Services.OpenApiDocs.Dtos.Documents;

/// <summary>Hvor dokumentet hentes fra, og hvor længe og hvor meget der højst læses. Grænserne kan kun gøres mindre end Docs-klientens.</summary>
public class FetchOpenApiRequestDto
{
    public Uri Url { get; set; } = null!;

    /// <summary>Højst så lang tid, inklusive læsning af svaret. Nul eller mere end klientens timeout giver klientens (30 sekunder).</summary>
    public TimeSpan Timeout { get; set; }

    /// <summary>Højst så mange bytes. Nul eller mere end klientens grænse giver klientens (10 MB).</summary>
    public long MaxBytes { get; set; }
}
