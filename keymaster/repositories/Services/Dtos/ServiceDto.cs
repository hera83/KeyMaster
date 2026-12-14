using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>En service med grænseflader og nøgler (kun secret-id'er, aldrig værdier).</summary>
public class ServiceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ServiceEnvironment Environment { get; set; }
    public string? Group { get; set; }
    public string? Description { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? Version { get; set; }
    public ServiceProjectType ProjectType { get; set; }
    public string? BaseUrl { get; set; }
    public string? OpenApiUrl { get; set; }
    public ServiceStatus Status { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedReason { get; set; }
    public Guid ConcurrencyStamp { get; set; }
    public string ContractVersion { get; set; } = string.Empty;
    public DateTime? KeysSyncedAt { get; set; }
    public DateTime? KeysSyncAttemptedAt { get; set; }
    public bool KeysStale { get; set; }
    public int KeysSyncFailures { get; set; }
    public int KeysSyncSuccesses { get; set; }

    /// <summary>Seneste test af Master Key, eller null, hvis den aldrig er testet.</summary>
    public KeyControllerTestDto? KeyControllerTest { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ServiceEndpointDto> Endpoints { get; set; } = [];
    public List<ServiceCredentialDto> Credentials { get; set; } = [];

    public string? UrlFor(ServiceEndpointKind kind) => Endpoints.FirstOrDefault(x => x.Kind == kind)?.Url;

    public ServiceCredentialDto? CredentialFor(ServiceCredentialPurpose purpose) => Credentials.FirstOrDefault(x => x.Purpose == purpose);
}
