namespace keymaster.Repositories.Secrets.Dtos;

/// <summary>Antal hemmeligheder krypteret med én nøgle, og om nøglen er indlæst. Nøgle-id'et er et hash-præfiks og ingen hemmelighed.</summary>
public class SecretKeyUsageDto
{
    public string KeyId { get; set; } = string.Empty;
    public int Count { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsLoaded { get; set; }
}
