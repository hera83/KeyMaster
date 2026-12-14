namespace keymaster.Services.HttpMonitor.Dtos.Probes;

/// <summary>Resultatet af et GET-kald i en kontrol. Message er redigeret med SecretRedactor og kan vises og logges.</summary>
public sealed class HttpProbeResultDto
{
    public HttpProbeOutcome Outcome { get; init; }

    /// <summary>Statuskoden, når servicen svarede (ved Redirect: omdirigeringens statuskode).</summary>
    public int? StatusCode { get; init; }

    /// <summary>HTTP-versionen i svaret, fx 1.1 eller 2.0.</summary>
    public string? HttpVersion { get; init; }

    /// <summary>Tiden til svarets headers.</summary>
    public TimeSpan Duration { get; init; }

    /// <summary>Forklaring på dansk. Tom, når servicen svarede.</summary>
    public string Message { get; init; } = string.Empty;
}
