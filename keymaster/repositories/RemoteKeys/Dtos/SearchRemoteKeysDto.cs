using keymaster.Repositories.Services.Dtos;

namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Filtre til listen over nøgler på tværs af services. Arkiverede services er aldrig med.</summary>
public class SearchRemoteKeysDto
{
    /// <summary>Søger i nøglens navn, preview, ejer, formål, forbruger og servicens navn.</summary>
    public string? Text { get; set; }

    public Guid? ServiceId { get; set; }
    public Guid? ConsumerId { get; set; }
    public KeyStatus? Status { get; set; }

    /// <summary>Kun nøgler med en udløbsdato senest dette tidspunkt. Sorterer efter udløb (de første først).</summary>
    public DateTime? ExpiresBefore { get; set; }

    /// <summary>Tidspunktet, udløb sammenlignes med.</summary>
    public DateTime Now { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;

    /// <summary>De services, brugeren har adgang til. Standardværdien giver ingen nøgler.</summary>
    public ServiceAccessDto Access { get; set; } = new();
}
