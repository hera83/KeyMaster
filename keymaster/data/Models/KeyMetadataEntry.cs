namespace keymaster.Data.Models;

/// <summary>
/// Det, KeyMaster ved om en nøgle ud over servicens egne felter: forbruger, e-mails, noter, om det er KeyMasters egen
/// systemnøgle, handlinger med ukendt udfald og tilbagekaldelse. Servicen kender ikke felterne, og synkroniseringen
/// overskriver dem aldrig. Én række pr. nøgle (RemoteKeyId). En oprettelse med ukendt udfald har endnu ingen nøgle
/// (RemoteKeyId er null), indtil en synkronisering finder den.
/// </summary>
public class KeyMetadataEntry : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>KeyMasters kopi af nøglen. Null, mens en oprettelse har ukendt udfald.</summary>
    public Guid? RemoteKeyId { get; set; }
    public RemoteKey? RemoteKey { get; set; }

    public Guid? ConsumerId { get; set; }
    public Consumer? Consumer { get; set; }

    /// <summary>Ejerens e-mail. Ejerens navn er nøglens contactName på servicen.</summary>
    public string? OwnerEmail { get; set; }

    public string? SecondaryEmail { get; set; }
    public string? Notes { get; set; }

    /// <summary>KeyMasters egen overvågningsnøgle. Værdien ligger i secret store som servicens overvågningsnøgle.</summary>
    public bool IsSystemKey { get; set; }

    /// <summary>En handling med ukendt udfald, der venter på afstemning, ellers null.</summary>
    public KeyPendingOperation? PendingOperation { get; set; }

    /// <summary>Navnet, en oprettelse med ukendt udfald brugte. Afstemningen leder efter en ny nøgle med det navn.</summary>
    public string? PendingName { get; set; }

    /// <summary>Hvornår handlingen med ukendt udfald blev startet.</summary>
    public DateTime? PendingSince { get; set; }

    /// <summary>Resultatet af seneste afstemning, fx at en nøgle blev oprettet uden at den rå værdi blev vist.</summary>
    public string? OutcomeNote { get; set; }

    /// <summary>Hvornår nøglen blev tilbagekaldt (slettet på servicen) fra KeyMaster. Historikken bevares.</summary>
    public DateTime? RevokedAt { get; set; }
}
