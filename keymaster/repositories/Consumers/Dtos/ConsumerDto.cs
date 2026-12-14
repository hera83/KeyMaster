using keymaster.Data.Models;

namespace keymaster.Repositories.Consumers.Dtos;

/// <summary>En forbruger af nøgler.</summary>
public class ConsumerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ConsumerType Type { get; set; }
    public string? OwnerName { get; set; }
    public string? PrimaryEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Purpose { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
