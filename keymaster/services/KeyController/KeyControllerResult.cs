namespace keymaster.Services.KeyController;

/// <summary>
/// Resultatet af et kald til en KeyController. Message er altid redigeret med SecretRedactor og kan vises og logges.
/// </summary>
public class KeyControllerResult
{
    public KeyControllerOutcome Outcome { get; init; }

    /// <summary>HTTP-statuskoden fra servicen, eller null, hvis der ikke kom et svar.</summary>
    public int? StatusCode { get; init; }

    /// <summary>Forklaring på dansk. Tom ved succes.</summary>
    public string Message { get; init; } = string.Empty;

    public TimeSpan Duration { get; init; }

    public bool IsSuccess => Outcome == KeyControllerOutcome.Success;

    /// <summary>True, når servicen svarede (også med en fejlstatus). False ved timeout, transportfejl og blokering.</summary>
    public bool Reached => StatusCode is not null;

    public static KeyControllerResult Succeeded(int statusCode, TimeSpan duration) =>
        new() { Outcome = KeyControllerOutcome.Success, StatusCode = statusCode, Duration = duration };

    public static KeyControllerResult Failed(KeyControllerOutcome outcome, string message, int? statusCode, TimeSpan duration) =>
        new() { Outcome = outcome, Message = message, StatusCode = statusCode, Duration = duration };
}
