namespace keymaster.Repositories.Secrets.Dtos;

/// <summary>Metadata om en hemmelighed. Indeholder aldrig værdien eller ciphertexten.</summary>
public class SecretDto
{
    public Guid Id { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string KeyId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
