using keymaster.Data.Models;

namespace keymaster.Repositories.AllowedDestinations.Dtos;

/// <summary>Felterne ved oprettelse og rettelse. Host skal være normaliseret af DestinationPattern.</summary>
public class SaveAllowedDestinationDto
{
    public string Host { get; set; } = string.Empty;
    public int? Port { get; set; }
    public OutboundPurpose? Purpose { get; set; }
    public bool AllowHttp { get; set; }
    public string? Description { get; set; }
}
