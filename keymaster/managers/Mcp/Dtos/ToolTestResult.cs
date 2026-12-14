namespace keymaster.Managers.Mcp.Dtos;

public enum ToolTestResult
{
    Success,
    NotFound,

    /// <summary>Tool'et er ikke read-only og ikke-destruktivt i det seneste katalog, eller kataloget mangler.</summary>
    NotSafe,

    /// <summary>Argumenterne eller den forventede tekst er ugyldige (Message siger hvorfor).</summary>
    Invalid,

    /// <summary>Servicen har allerede det højeste antal tool-tests.</summary>
    LimitReached
}
