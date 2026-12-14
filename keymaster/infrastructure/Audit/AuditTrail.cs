using System.Diagnostics;
using System.Security.Claims;
using keymaster.Infrastructure.Authentication;
using keymaster.Repositories.AuditEntries.Dtos;
using keymaster.Repositories.AuditEntries.Interfaces;

namespace keymaster.Infrastructure.Audit;

/// <summary>Udfylder aktør og korrelations-id ud fra requesten og gemmer linjen via repositoriet, som redigerer secrets.</summary>
public class AuditTrail(IAuditEntryRepository auditEntryRepository, IHttpContextAccessor httpContextAccessor) : IAuditTrail
{
    public const string SystemActor = "System";
    public const string AnonymousActor = "Anonym";

    public async Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        var context = httpContextAccessor.HttpContext;
        var user = context?.User;
        var isAuthenticated = user?.Identity?.IsAuthenticated == true;

        var actorId = record.ActorId ?? (isAuthenticated ? UserPrincipalFactory.GetUserId(user!) : null);
        var actorName = record.ActorName
            ?? (isAuthenticated ? user!.FindFirstValue(ClaimTypes.Name) : null)
            ?? (context is null ? SystemActor : AnonymousActor);

        await auditEntryRepository.AddAsync(new CreateAuditEntryDto
        {
            ActorId = actorId,
            ActorName = actorName,
            Action = record.Action,
            TargetType = record.TargetType,
            TargetId = record.TargetId,
            TargetName = record.TargetName,
            ServiceId = record.ServiceId,
            ServiceName = record.ServiceName,
            Environment = record.Environment,
            CorrelationId = Activity.Current?.TraceId.ToString() ?? context?.TraceIdentifier,
            Result = record.Result,
            Reason = record.Reason,
            Changes = record.Changes
        }, cancellationToken);
    }
}
