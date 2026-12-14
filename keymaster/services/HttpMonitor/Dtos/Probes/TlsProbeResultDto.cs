using System.Net.Security;

namespace keymaster.Services.HttpMonitor.Dtos.Probes;

/// <summary>Resultatet af en TLS-kontrol. Message er redigeret med SecretRedactor og kan vises og logges.</summary>
public sealed class TlsProbeResultDto
{
    /// <summary>Responded: forhandlingen gav et certifikat (gyldigt eller ej, se Errors).</summary>
    public HttpProbeOutcome Outcome { get; init; }

    public DateTime? NotAfterUtc { get; init; }
    public string? Subject { get; init; }
    public string? Issuer { get; init; }

    /// <summary>None, når certifikatet er gyldigt.</summary>
    public SslPolicyErrors Errors { get; init; }

    /// <summary>Den forhandlede protokol, fx Tls13. Kun når certifikatet er gyldigt.</summary>
    public string? Protocol { get; init; }

    public TimeSpan Duration { get; init; }

    public string Message { get; init; } = string.Empty;
}
