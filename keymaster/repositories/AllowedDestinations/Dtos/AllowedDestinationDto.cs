using keymaster.Data.Models;

namespace keymaster.Repositories.AllowedDestinations.Dtos;

public class AllowedDestinationDto
{
    public Guid Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public int? Port { get; set; }
    public OutboundPurpose? Purpose { get; set; }
    public bool AllowHttp { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
