using System.Diagnostics;

namespace keymaster.Services.KeyController;

/// <summary>
/// Forbindelsen til én services KeyController: adressen (fx https://service.example/api/Keys) og Master Key.
/// Kommer pr. kald fra en manager, der henter Master Key i secret store lige før kaldet. ToString viser aldrig nøglen.
/// </summary>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class KeyControllerConnection(Uri baseUrl, string masterKey, TimeSpan? timeout = null)
{
    /// <summary>KeyControllerens adresse. Operationerne ligger under den: GetAll, GetById/{id}, Create osv.</summary>
    public Uri BaseUrl { get; } = baseUrl;

    /// <summary>Master Key i klartekst. Sendes kun i headeren x-api-key og må aldrig logges, gemmes eller vises.</summary>
    internal string MasterKey { get; } = masterKey;

    /// <summary>Timeout for ét kald, eller klientens standard på 30 sekunder (null).</summary>
    public TimeSpan? Timeout { get; } = timeout;

    public override string ToString() => $"KeyController {BaseUrl.GetLeftPart(UriPartial.Authority)}";
}
