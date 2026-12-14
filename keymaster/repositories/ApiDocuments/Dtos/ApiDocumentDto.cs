namespace keymaster.Repositories.ApiDocuments.Dtos;

/// <summary>Et hentet OpenAPI-dokument med indholdet (redigeret for secrets). Indholdet er utroværdig tekst.</summary>
public class ApiDocumentDto : ApiDocumentSummaryDto
{
    public string? Content { get; set; }
}
