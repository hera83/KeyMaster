namespace keymaster.Repositories.ApiDocuments.Dtos;

/// <summary>Et dokument, der er hentet og læst. Content er allerede redigeret for secrets.</summary>
public class SaveFetchedApiDocumentDto
{
    public string SourceUrl { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? SpecVersion { get; set; }
    public string? Title { get; set; }
    public string? DocumentVersion { get; set; }
    public int OperationCount { get; set; }
    public DateTime FetchedAt { get; set; }
}
