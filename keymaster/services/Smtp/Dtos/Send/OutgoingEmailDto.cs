namespace keymaster.Services.Smtp.Dtos.Send;

/// <summary>Én mail til én modtager. Emne og indhold er færdigt renderet. Message-ID er uden vinkelparenteser.</summary>
public sealed class OutgoingEmailDto
{
    public string To { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string TextBody { get; init; } = string.Empty;
    public string HtmlBody { get; init; } = string.Empty;
    public string MessageId { get; init; } = string.Empty;
}
