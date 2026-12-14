namespace keymaster.Infrastructure.Audit;

/// <summary>Skriver i revisionsloggen. Tværgående som ILogger: controllere, managers og baggrundsjob bruger den ved siden af deres egne afhængigheder.</summary>
public interface IAuditTrail
{
    Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default);
}
