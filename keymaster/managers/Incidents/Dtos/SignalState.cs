namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Et endpoints tilstand for én hændelsestype ud fra overvågningen og reglens grænser.</summary>
public enum SignalState
{
    /// <summary>Fejler mindst så mange gange i træk, som reglen kræver.</summary>
    Failing,
    /// <summary>Er lykkedes mindst så mange gange i træk, som reglen kræver til raskmelding.</summary>
    Healthy,
    /// <summary>Overvåges ikke: slået fra, ikke konfigureret, eller servicen er arkiveret.</summary>
    NotMonitored,
    /// <summary>Hverken eller endnu (fx én fejl, ukendt eller ikke målt). Ændrer ikke en hændelse.</summary>
    Pending
}
