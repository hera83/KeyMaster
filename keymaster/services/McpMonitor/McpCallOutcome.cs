using System.ComponentModel.DataAnnotations;

namespace keymaster.Services.McpMonitor;

/// <summary>Hvordan et kald til en MCP-server endte. Fjerne fejl klassificeres i stedet for at blive kastet.</summary>
public enum McpCallOutcome
{
    /// <summary>Serveren svarede som forventet efter MCP-protokollen.</summary>
    [Display(Name = "Svarede")]
    Success,

    /// <summary>Serveren svarede med en HTTP-fejl (StatusCode er sat), fx 401, 404 eller 503.</summary>
    [Display(Name = "HTTP-fejl")]
    HttpStatus,

    [Display(Name = "Timeout")]
    Timeout,

    [Display(Name = "Navnet kunne ikke slås op (DNS)")]
    DnsFailure,

    [Display(Name = "Forbindelsen mislykkedes")]
    ConnectionFailed,

    [Display(Name = "TLS-fejl")]
    TlsFailure,

    [Display(Name = "Omdirigering")]
    Redirect,

    [Display(Name = "Blokeret af KeyMaster")]
    Blocked,

    /// <summary>Serveren svarede med et JSON-RPC-error (JsonRpcCode er sat).</summary>
    [Display(Name = "JSON-RPC-fejl")]
    JsonRpcError,

    /// <summary>KeyMaster og serveren har ingen protokolversion til fælles.</summary>
    [Display(Name = "Protokolversionen understøttes ikke")]
    UnsupportedProtocol,

    /// <summary>Svaret kunne ikke læses som MCP (ugyldig JSON, forkert indholdstype eller afbrudt strøm).</summary>
    [Display(Name = "Ugyldigt svar")]
    InvalidResponse,

    /// <summary>Svaret eller kataloget var større end grænserne (1 MB pr. svar, sider og poster i kataloget).</summary>
    [Display(Name = "Svaret er for stort")]
    TooLarge
}
