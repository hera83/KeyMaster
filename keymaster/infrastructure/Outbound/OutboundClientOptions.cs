using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>En navngiven udgående HttpClient: formål, timeout og den største svar-body, der læses.</summary>
public sealed record OutboundClientOptions(string Name, OutboundPurpose Purpose, TimeSpan Timeout, long MaxResponseBytes);
