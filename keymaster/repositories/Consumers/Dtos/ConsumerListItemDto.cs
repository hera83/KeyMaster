using keymaster.Data.Models;

namespace keymaster.Repositories.Consumers.Dtos;

/// <summary>En forbruger på listen med antal services og nøgler, brugeren har adgang til.</summary>
public class ConsumerListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ConsumerType Type { get; set; }
    public string? OwnerName { get; set; }
    public string? PrimaryEmail { get; set; }

    /// <summary>Services, forbrugeren har nøgler på, der findes (ikke fjernede eller tilbagekaldte).</summary>
    public int ServiceCount { get; set; }

    /// <summary>Nøgler, der findes på servicerne.</summary>
    public int KeyCount { get; set; }
}
