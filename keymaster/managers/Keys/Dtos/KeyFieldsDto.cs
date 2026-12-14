namespace keymaster.Managers.Keys.Dtos;

/// <summary>
/// Felterne på en nøgle. Navn, ansvarlig, formål og udløb ejes af servicen (name, contactName, contactNote og expiresAt).
/// Forbruger, e-mails og noter er kun KeyMasters egne.
/// </summary>
public class KeyFieldsDto
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Den ansvarlige (servicens contactName).</summary>
    public string? OwnerName { get; set; }

    /// <summary>Formålet (servicens contactNote).</summary>
    public string? Purpose { get; set; }

    /// <summary>Udløbstidspunktet i UTC (midnat efter den valgte dato i KeyMaster:TimeZone), eller null for ingen udløb.</summary>
    public DateTime? ExpiresAt { get; set; }

    public Guid? ConsumerId { get; set; }
    public string? OwnerEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Notes { get; set; }
}
