using keymaster.Data.Models;

namespace keymaster.Repositories.Consumers.Dtos;

/// <summary>Felterne ved oprettelse og rettelse af en forbruger. De er de samme begge steder.</summary>
public class SaveConsumerDto
{
    public string Name { get; set; } = string.Empty;
    public ConsumerType Type { get; set; }
    public string? OwnerName { get; set; }
    public string? PrimaryEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Purpose { get; set; }
    public string? Notes { get; set; }
}
