namespace keymaster.Managers.Services.Dtos;

/// <summary>Udfaldet af en ændring af en af servicens nøgler.</summary>
public enum ServiceKeyResult
{
    NotFound,

    /// <summary>Servicen er arkiveret, og dens nøgler kan ikke ændres.</summary>
    InvalidStatus,

    Added,
    Replaced,
    Removed,

    /// <summary>Der var ingen nøgle at fjerne.</summary>
    NotSet
}
