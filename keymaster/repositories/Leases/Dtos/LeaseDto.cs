namespace keymaster.Repositories.Leases.Dtos;

/// <summary>En lease: hvem ejer arbejdet med navnet, og hvornår udløber den.</summary>
public class LeaseDto
{
    public string Name { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
