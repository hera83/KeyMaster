using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationJobs.Dtos;

/// <summary>En mail i mailkøen uden indhold (til lister og kontrol).</summary>
public class NotificationJobDto
{
    public Guid Id { get; set; }
    public NotificationSource Source { get; set; }
    public EmailTemplateType TemplateType { get; set; }
    public int TemplateVersion { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public ServiceEnvironment? ServiceEnvironment { get; set; }
    public Guid? RelatedId { get; set; }
    public int? ExpiryRevision { get; set; }
    public string? DedupKey { get; set; }
    public NotificationJobState State { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseUntil { get; set; }
    public string? ErrorCode { get; set; }
    public string? LastError { get; set; }
    public string? MessageId { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
