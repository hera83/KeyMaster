using keymaster.Services.KeyController;

namespace keymaster.Infrastructure.Secrets;

/// <summary>En rå nøgle, der venter på at blive vist én gang. Værdien kan kun læses med Value.Reveal().</summary>
public sealed record OneTimeSecret(
    Guid UserId,
    KeySecret Value,
    Guid KeyId,
    string KeyName,
    string ServiceSummary,
    bool IsRotation,
    DateTimeOffset ExpiresAt);
