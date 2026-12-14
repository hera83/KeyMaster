namespace keymaster.ViewModels.Documentation;

/// <summary>Siden OpenAPI-kontrakt. Alle tekster fra dokumentet er utroværdige og vises kun som tekst.</summary>
public class OpenApiDocumentationViewModel
{
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;
    public string? OpenApiUrl { get; set; }
    public bool IsArchived { get; set; }

    /// <summary>Brugeren må klikke på Hent igen (KeyManagement), og servicen har en adresse og er ikke arkiveret.</summary>
    public bool CanRefresh { get; set; }

    /// <summary>Brugeren må rette servicen (Administrator), så siden kan linke til formularen.</summary>
    public bool CanEditService { get; set; }

    public bool HasDocument { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public string? LastError { get; set; }
    public DateTime? FetchedAt { get; set; }
    public DateTime? ChangedAt { get; set; }
    public string? SourceUrl { get; set; }
    public string? SpecVersion { get; set; }
    public string? Title { get; set; }
    public string? DocumentVersion { get; set; }
    public string? Description { get; set; }
    public int OperationCount { get; set; }
    public string? SizeText { get; set; }
    public string? Hash { get; set; }
    public string? ParseError { get; set; }

    public List<OpenApiOperationViewModel> Operations { get; set; } = [];

    /// <summary>Dokumentet som JSON (pænt formateret, højst JsonMaxLength tegn).</summary>
    public string? JsonText { get; set; }
    public bool JsonTruncated { get; set; }
}
