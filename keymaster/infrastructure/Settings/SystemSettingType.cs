namespace keymaster.Infrastructure.Settings;

/// <summary>Hvordan en systemindstillings værdi kontrolleres og gemmes (altid som tekst).</summary>
public enum SystemSettingType
{
    /// <summary>Kort tekst uden kontroltegn.</summary>
    Text,

    /// <summary>En absolut http- eller https-adresse uden brugernavn, query og fragment, eller tom.</summary>
    Url,

    /// <summary>Et IANA-navn på en tidszone, fx Europe/Copenhagen.</summary>
    TimeZone,

    /// <summary>En af de faste værdier i definitionens Choices.</summary>
    Choice,

    /// <summary>Et helt tal mellem Min og Max.</summary>
    Integer,

    /// <summary>true eller false.</summary>
    Boolean
}
