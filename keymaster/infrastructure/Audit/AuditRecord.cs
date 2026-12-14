using keymaster.Data.Models;

namespace keymaster.Infrastructure.Audit;

/// <summary>
/// En handling, der skal i revisionsloggen. Aktør og korrelations-id udfyldes af <see cref="IAuditTrail"/> ud fra requesten,
/// medmindre ActorId/ActorName er sat (fx ved login, hvor brugeren ikke er logget ind endnu, og i baggrundsjob).
/// </summary>
public class AuditRecord
{
    public string Action { get; set; } = string.Empty;
    public AuditResult Result { get; set; } = AuditResult.Success;
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? TargetName { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? Environment { get; set; }
    public string? Reason { get; set; }
    public string? Changes { get; set; }
    public Guid? ActorId { get; set; }
    public string? ActorName { get; set; }
}
