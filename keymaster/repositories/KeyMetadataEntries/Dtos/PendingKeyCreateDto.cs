using keymaster.Data.Models;

namespace keymaster.Repositories.KeyMetadataEntries.Dtos;

/// <summary>En oprettelse med ukendt udfald, der venter på afstemning, med servicen og forbrugeren til listen.</summary>
public class PendingKeyCreateDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public ServiceEnvironment ServiceEnvironment { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime PendingSince { get; set; }
    public string? ConsumerName { get; set; }
}
