namespace keymaster.Repositories.Services.Dtos;

/// <summary>En ny service med id'erne på dens nøgler, som allerede ligger i secret store.</summary>
public class CreateServiceDto : SaveServiceDto
{
    public Guid MasterKeySecretId { get; set; }
    public Guid? MonitorKeySecretId { get; set; }
}
