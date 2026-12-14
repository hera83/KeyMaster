namespace keymaster.Managers.Documentation.Dtos;

/// <summary>Udfaldet af Hent igen.</summary>
public enum RefreshOpenApiResult
{
    /// <summary>Dokumentet er hentet og er nyt eller ændret.</summary>
    Fetched,

    /// <summary>Dokumentet er hentet og er det samme som sidst.</summary>
    Unchanged,

    /// <summary>Hentningen mislykkedes. Det forrige dokument er beholdt, og fejlen er gemt.</summary>
    Failed,

    NotFound,

    /// <summary>Servicen er arkiveret.</summary>
    Archived,

    /// <summary>Servicen har ingen OpenAPI-adresse.</summary>
    NoUrl
}
