using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Managers.Keys.Dtos;

/// <summary>KeyMasters overvågningsnøgle på en service (systemnøglen). Kun navn og preview, aldrig værdien.</summary>
public class MonitorKeyDto
{
    /// <summary>Nøglens id i KeyMaster (RemoteKeys.Id).</summary>
    public Guid KeyId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;

    /// <summary>Kun Aktiv kan roteres. Ellers opretter Skift overvågningsnøgle en ny.</summary>
    public KeyStatus Status { get; set; }

    /// <summary>Hvornår værdien sidst blev skiftet på servicen (rotation eller oprettelse), UTC.</summary>
    public DateTime ChangedAt { get; set; }
}
