namespace keymaster.ViewModels.Shared;

/// <summary>
/// Knappen Skift overvågningsnøgle (partialet _MonitorKeyAction): KeyMaster roterer sin egen overvågningsnøgle på servicen
/// eller opretter den. Bruges på Overblik, siden Overvågningsnøgle og fanerne API-nøgler, MCP og REST API.
/// </summary>
public class MonitorKeyActionViewModel
{
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Servicen har en overvågningsnøgle i secret store (oprettet af KeyMaster eller sat i hånden).</summary>
    public bool HasMonitorKey { get; set; }

    /// <summary>KeyMasters egen nøgle på servicen, eller null (ingen, eller nøglen er sat i hånden).</summary>
    public MonitorKeyViewModel? Key { get; set; }

    /// <summary>Administrator: kun administratorer kan skifte overvågningsnøglen.</summary>
    public bool IsAdministrator { get; set; }

    /// <summary>Hvorfor KeyMaster ikke selv kan lave nøglen lige nu (kladde, pauset, ukendt kontrakt), eller null.</summary>
    public string? UnavailableReason { get; set; }

    /// <summary>Lokal adresse, handlingen sender tilbage til.</summary>
    public string? ReturnUrl { get; set; }

    /// <summary>Klassen på knappen, fx "btn" eller "btn primary".</summary>
    public string ButtonClass { get; set; } = "btn";

    /// <summary>Vis linket til siden, hvor en nøgle kan indsættes i hånden.</summary>
    public bool ShowManualLink { get; set; }

    public bool CanChange => IsAdministrator && UnavailableReason is null;

    /// <summary>KeyMasters egen nøgle er aktiv og roteres, når der klikkes.</summary>
    public bool Rotates => Key?.IsActive == true;

    public string ButtonText => HasMonitorKey ? "Skift overvågningsnøgle" : "Opret overvågningsnøgle";

    /// <summary>Teksten i bekræftelsesdialogen.</summary>
    public string Consequence => Rotates
        ? $"KeyMaster giver nøglen \"{Key!.Name}\" ({Key.KeyPreview}) en ny værdi på {ServiceName} og gemmer den krypteret. " +
          "Den gamle værdi holder op med at virke med det samme. Du skal ikke kopiere eller indsætte noget."
        : $"KeyMaster opretter nøglen \"KeyMaster overvågning\" på {ServiceName} og gemmer værdien krypteret. Du skal ikke kopiere eller indsætte noget." +
          (Key is not null
              ? $" Den nuværende overvågningsnøgle ({Key.Name}) er {Key.StatusText.ToLowerInvariant()} og bruges ikke mere."
              : HasMonitorKey
                  ? " Den nøgle, der er sat i hånden nu, virker stadig på servicen, indtil den tilbagekaldes."
                  : string.Empty);
}
