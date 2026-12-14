using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>En nøgle til servicen. Kun id'et i secret store, aldrig værdien.</summary>
public class ServiceCredentialDto
{
    public ServiceCredentialPurpose Purpose { get; set; }
    public Guid SecretId { get; set; }
    public DateTime? LastValidatedAt { get; set; }
    public DateTime? RotatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
