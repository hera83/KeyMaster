using System.Diagnostics;

namespace keymaster.Services.HttpMonitor;

/// <summary>
/// Et GET-kald i en kontrol: adressen, timeout og evt. overvågningsnøglen. Nøglen sendes kun i headeren x-api-key og
/// må aldrig logges, gemmes eller vises. ToString viser aldrig nøglen.
/// </summary>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class HttpProbeRequest(Uri url, TimeSpan timeout, string? apiKey = null)
{
    public Uri Url { get; } = url;

    public TimeSpan Timeout { get; } = timeout;

    internal string? ApiKey { get; } = apiKey;

    public bool HasApiKey => !string.IsNullOrEmpty(ApiKey);

    public override string ToString() => $"GET {Url.GetLeftPart(UriPartial.Path)}";
}
