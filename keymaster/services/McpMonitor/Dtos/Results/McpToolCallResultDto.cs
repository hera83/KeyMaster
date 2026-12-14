namespace keymaster.Services.McpMonitor.Dtos.Results;

/// <summary>
/// Kaldet af ét tool. Svarets indhold returneres aldrig og gemmes ikke: kun om tool'et meldte en fejl, og om den forventede
/// tekst stod i svaret.
/// </summary>
public sealed class McpToolCallResultDto : McpResultDto
{
    /// <summary>Tool'et svarede med isError: true.</summary>
    public bool IsError { get; init; }

    /// <summary>Om svaret indeholdt den forventede tekst. Null, når der ikke var nogen forventet tekst.</summary>
    public bool? ExpectedTextFound { get; init; }
}
