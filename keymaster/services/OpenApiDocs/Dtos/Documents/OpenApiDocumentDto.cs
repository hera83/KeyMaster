namespace keymaster.Services.OpenApiDocs.Dtos.Documents;

/// <summary>Et OpenAPI-dokument (3.x) eller Swagger-dokument (2.0) læst som tekst. Alle tekster er utroværdige og vises kun som tekst.</summary>
public class OpenApiDocumentDto
{
    /// <summary>openapi- eller swagger-feltet, fx 3.1.1 eller 2.0.</summary>
    public string SpecVersion { get; set; } = string.Empty;

    public string? Title { get; set; }

    public string? Version { get; set; }

    public string? Description { get; set; }

    /// <summary>Antal operationer i dokumentet (også dem ud over Operations).</summary>
    public int OperationCount { get; set; }

    /// <summary>Operationerne i dokumentets rækkefølge, højst OpenApiDocumentParser.MaxOperations.</summary>
    public List<OpenApiOperationDto> Operations { get; set; } = [];
}
