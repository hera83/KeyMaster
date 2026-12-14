namespace keymaster.Repositories.ApiDocuments.Dtos;

/// <summary>Et hentet OpenAPI-dokument uden indhold: metadata, tidspunkter og seneste fejl.</summary>
public class ApiDocumentSummaryDto
{
    public Guid ServiceId { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
    public bool HasContent { get; set; }
    public string? ContentHash { get; set; }
    public long SizeBytes { get; set; }
    public string? SpecVersion { get; set; }
    public string? Title { get; set; }
    public string? DocumentVersion { get; set; }
    public int OperationCount { get; set; }
    public DateTime? FetchedAt { get; set; }
    public DateTime? ChangedAt { get; set; }
    public DateTime LastAttemptAt { get; set; }
    public string? LastError { get; set; }
}
