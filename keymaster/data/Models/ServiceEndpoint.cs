namespace keymaster.Data.Models;

/// <summary>En af servicens grænseflader. Findes kun, når adressen er udfyldt (REST og MCP er valgfri).</summary>
public class ServiceEndpoint : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }
    public ServiceEndpointKind Kind { get; set; }

    /// <summary>Den fulde adresse, fx https://service.example/api/Keys.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Adressen normaliseret (små bogstaver, uden afsluttende /) til kontrol af dubletter.</summary>
    public string UrlKey { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    /// <summary>Timeout for checks i sekunder, eller klientens standard (null). Bruges fra step 10.</summary>
    public int? TimeoutSeconds { get; set; }

    /// <summary>Den forventede HTTP-status ved et check, eller 200 (null). Bruges fra step 10.</summary>
    public int? ExpectedStatus { get; set; }
}
