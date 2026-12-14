namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Filter for KeyNotificationTargetDto.</summary>
public class SearchKeyNotificationTargetsDto
{
    /// <summary>Kun denne nøgle (også når den ikke længere kan få påmindelser).</summary>
    public Guid? KeyId { get; set; }

    public Guid? ServiceId { get; set; }

    /// <summary>
    /// Kun nøgler, der kan få påmindelser: til stede på servicen, aktive, med udløb, ikke tilbagekaldt og på en aktiv eller
    /// pauset service.
    /// </summary>
    public bool OnlyEligible { get; set; }

    /// <summary>Kun nøgler, der udløber fra og med dette tidspunkt.</summary>
    public DateTime? ExpiresFrom { get; set; }

    /// <summary>Kun nøgler, der udløber før dette tidspunkt.</summary>
    public DateTime? ExpiresBefore { get; set; }
}
