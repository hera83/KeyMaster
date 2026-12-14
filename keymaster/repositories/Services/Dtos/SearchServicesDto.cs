using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

public class SearchServicesDto
{
    /// <summary>Del af navn, beskrivelse, gruppe, ansvarlig eller en af servicens URL'er.</summary>
    public string? Text { get; set; }

    public ServiceEnvironment? Environment { get; set; }
    public string? Group { get; set; }

    /// <summary>Uden status vises alle, der ikke er arkiveret. Arkiverede vises kun med status Arkiveret.</summary>
    public ServiceStatus? Status { get; set; }

    /// <summary>Den ansvarliges navn (præcis værdi fra filteret).</summary>
    public string? Owner { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;

    /// <summary>Brugerens adgang. Kun services, brugeren har adgang til, kommer med.</summary>
    public ServiceAccessDto Access { get; set; } = new();
}
