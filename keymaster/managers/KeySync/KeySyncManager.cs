using System.Diagnostics;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Managers.KeySync.Dtos;
using keymaster.Managers.KeySync.Interfaces;
using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.KeyMetadataEntries.Interfaces;
using keymaster.Repositories.Leases.Interfaces;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.SyncRuns.Dtos;
using keymaster.Repositories.SyncRuns.Interfaces;
using keymaster.Services.KeyController;
using keymaster.Services.KeyController.Dtos.Keys;
using keymaster.Services.KeyController.Interfaces;

namespace keymaster.Managers.KeySync;

/// <summary>
/// Test af Master Key, aktivering og synkronisering af servicens nøgler fra KeyController til den lokale kopi (RemoteKeys).
/// Master Key hentes i secret store lige før kaldet og forlader aldrig manageren.
/// Skriver selv i revisionsloggen, fordi synkroniseringen også kører fra KeySyncWorker uden en controller.
/// </summary>
public class KeySyncManager(
    IServiceRepository serviceRepository,
    IRemoteKeyRepository remoteKeyRepository,
    IKeyMetadataEntryRepository keyMetadataEntryRepository,
    ISyncRunRepository syncRunRepository,
    ILeaseRepository leaseRepository,
    ISecretRepository secretRepository,
    IKeyControllerService keyControllerService,
    IAuditTrail auditTrail,
    TimeProvider timeProvider,
    ILogger<KeySyncManager> logger) : IKeySyncManager
{
    /// <summary>Leasen er længere end et kald kan tage (30 sekunder som standard), så den aldrig udløber midt i en synkronisering.</summary>
    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    public static string LeaseName(Guid serviceId) => $"keysync:{serviceId}";

    /// <summary>Tolerance for forskel mellem servicens og KeyMasters ure, når en handling med ukendt udfald afstemmes.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    public async Task<MasterKeyTestResultDto> TestMasterKeyAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new MasterKeyTestResultDto { Status = MasterKeyTestStatus.NotFound, Message = "Servicen findes ikke." };
        }
        if (service.Status == ServiceStatus.Archived)
        {
            return new MasterKeyTestResultDto { Status = MasterKeyTestStatus.InvalidStatus, Message = "Servicen er arkiveret." };
        }

        var (connection, missing) = await ConnectAsync(service, cancellationToken);
        if (connection is null)
        {
            return new MasterKeyTestResultDto { Status = MasterKeyTestStatus.NotConfigured, Message = missing! };
        }

        var result = await keyControllerService.ValidateAsync(connection, cancellationToken);
        var now = Now();
        await serviceRepository.RecordKeyControllerTestAsync(serviceId, new KeyControllerTestDto
        {
            TestedAt = now,
            Outcome = result.Outcome.ToString(),
            Message = result.IsSuccess ? null : result.Message,
            StatusCode = result.StatusCode,
            DurationMs = (long)result.Duration.TotalMilliseconds,
            KeyCount = result.IsSuccess ? result.Value : null
        }, cancellationToken);

        await auditTrail.RecordAsync(Record(service, AuditActions.ServiceMasterKeyTested,
            result.IsSuccess ? AuditResult.Success : AuditResult.Failure,
            result.IsSuccess ? $"Udfald: {result.Outcome.GetDisplayName()}. Nøgler: {result.Value}" : Failure(result)), cancellationToken);

        var test = new MasterKeyTestResultDto
        {
            Status = result.IsSuccess ? MasterKeyTestStatus.Succeeded : MasterKeyTestStatus.Failed,
            Outcome = result.Outcome,
            Message = result.Message,
            KeyCount = result.IsSuccess ? result.Value : null
        };

        if (!result.IsSuccess)
        {
            logger.LogWarning("Master Key test for service {ServiceId} failed: {Outcome}", serviceId, result.Outcome);
            return test;
        }

        await serviceRepository.MarkCredentialValidatedAsync(serviceId, ServiceCredentialPurpose.Master, now, cancellationToken);
        if (service.Status == ServiceStatus.Draft && await serviceRepository.ActivateAsync(serviceId, now, cancellationToken))
        {
            test.Activated = true;
            await auditTrail.RecordAsync(Record(service, AuditActions.ServiceActivated, AuditResult.Success,
                $"Status: {ServiceStatus.Draft.GetDisplayName()} → {ServiceStatus.Active.GetDisplayName()}"), cancellationToken);
            test.Sync = await SyncAsync(serviceId, SyncTrigger.Activation, cancellationToken);
        }

        return test;
    }

    public async Task<KeySyncResultDto> SyncAsync(Guid serviceId, SyncTrigger trigger, CancellationToken cancellationToken = default)
    {
        var owner = Guid.NewGuid().ToString("N");
        var leaseName = LeaseName(serviceId);
        if (!await leaseRepository.TryAcquireAsync(leaseName, owner, LeaseDuration, cancellationToken))
        {
            return new KeySyncResultDto
            {
                Status = KeySyncStatus.AlreadyRunning,
                Message = "En anden synkronisering af servicen kører allerede. Prøv igen om lidt."
            };
        }

        // Baggrundsjob har ingen request. En aktivitet giver synkroniseringen et korrelations-id i log og revisionslog.
        using var activity = Activity.Current is null ? new Activity("keymaster.keysync").Start() : null;
        try
        {
            return await SyncWithLeaseAsync(serviceId, trigger, cancellationToken);
        }
        finally
        {
            await leaseRepository.ReleaseAsync(leaseName, owner, CancellationToken.None);
        }
    }

    public async Task<int> SyncDueAsync(TimeSpan interval, int limit, CancellationToken cancellationToken = default)
    {
        var due = await serviceRepository.GetDueForKeySyncAsync(Now() - interval, limit, cancellationToken);
        foreach (var serviceId in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await SyncAsync(serviceId, SyncTrigger.Scheduled, cancellationToken);
        }

        return due.Count;
    }

    public async Task<KeyControllerOverviewDto> GetOverviewAsync(Guid serviceId, int recentRuns, CancellationToken cancellationToken = default) => new()
    {
        Keys = await remoteKeyRepository.GetCountsAsync(serviceId, cancellationToken),
        RecentRuns = await syncRunRepository.GetRecentAsync(serviceId, recentRuns, cancellationToken)
    };

    private async Task<KeySyncResultDto> SyncWithLeaseAsync(Guid serviceId, SyncTrigger trigger, CancellationToken cancellationToken)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new KeySyncResultDto { Status = KeySyncStatus.NotFound, Message = "Servicen findes ikke." };
        }
        if (service.Status != ServiceStatus.Active)
        {
            var message = service.Status == ServiceStatus.Draft
                ? "Servicen er en kladde. Test Master Key først, så bliver den aktiv og synkroniseres."
                : $"Servicen er {service.Status.GetDisplayName().ToLowerInvariant()} og synkroniseres ikke.";
            return new KeySyncResultDto { Status = KeySyncStatus.InvalidStatus, Message = message };
        }

        var (connection, missing) = await ConnectAsync(service, cancellationToken);
        if (connection is null)
        {
            return new KeySyncResultDto { Status = KeySyncStatus.NotConfigured, Message = missing! };
        }

        var startedAt = Now();
        var run = await syncRunRepository.StartAsync(new StartSyncRunDto
        {
            ServiceId = serviceId,
            Trigger = trigger,
            StartedAt = startedAt,
            CorrelationId = Activity.Current?.TraceId.ToString()
        }, cancellationToken);

        var snapshot = await keyControllerService.GetSnapshotAsync(connection, cancellationToken);
        var completedAt = Now();
        var durationMs = (long)snapshot.Duration.TotalMilliseconds;

        if (!snapshot.IsSuccess)
        {
            // Ufuldstændigt eller fejlet svar: intet skrives i kopien. Den bevares og markeres forældet.
            await syncRunRepository.CompleteAsync(run.Id, new CompleteSyncRunDto
            {
                CompletedAt = completedAt,
                Outcome = SyncRunOutcome.Failed,
                ErrorCode = snapshot.Outcome.ToString(),
                ErrorMessage = snapshot.Message,
                DurationMs = durationMs
            }, cancellationToken);
            await serviceRepository.RecordKeySyncAsync(serviceId, completedAt, succeeded: false, cancellationToken);

            logger.LogWarning("Key sync ({Trigger}) for service {ServiceId} failed: {Outcome}", trigger, serviceId, snapshot.Outcome);

            // Planlagte fejl skrives kun, når kopien går fra frisk til forældet, så en service, der er nede, ikke fylder loggen.
            if (trigger != SyncTrigger.Scheduled)
            {
                await auditTrail.RecordAsync(Record(service, AuditActions.ServiceKeysSynced, AuditResult.Failure, Failure(snapshot)), cancellationToken);
            }
            else if (!service.KeysStale)
            {
                await auditTrail.RecordAsync(Record(service, AuditActions.ServiceKeysSyncFailed, AuditResult.Failure, Failure(snapshot)), cancellationToken);
            }

            return new KeySyncResultDto
            {
                Status = KeySyncStatus.Failed,
                Outcome = snapshot.Outcome,
                Message = snapshot.Message,
                SyncRunId = run.Id
            };
        }

        var applied = await remoteKeyRepository.ApplySnapshotAsync(serviceId, [.. snapshot.Value!.Select(ToSnapshotItem)], completedAt, cancellationToken);
        await syncRunRepository.CompleteAsync(run.Id, new CompleteSyncRunDto
        {
            CompletedAt = completedAt,
            Outcome = SyncRunOutcome.Succeeded,
            KeyCount = applied.KeyCount,
            AddedCount = applied.Added,
            UpdatedCount = applied.Updated,
            RemovedCount = applied.Removed,
            DurationMs = durationMs
        }, cancellationToken);
        await serviceRepository.RecordKeySyncAsync(serviceId, completedAt, succeeded: true, cancellationToken);
        await serviceRepository.MarkCredentialValidatedAsync(serviceId, ServiceCredentialPurpose.Master, completedAt, cancellationToken);

        if (trigger != SyncTrigger.Scheduled)
        {
            await auditTrail.RecordAsync(Record(service, AuditActions.ServiceKeysSynced, AuditResult.Success,
                $"Udløser: {trigger.GetDisplayName()}. {Counts(applied)}"), cancellationToken);
        }

        var reconciled = await ReconcileAsync(service, startedAt, cancellationToken);

        return new KeySyncResultDto
        {
            Status = KeySyncStatus.Succeeded,
            Outcome = snapshot.Outcome,
            SyncRunId = run.Id,
            KeyCount = applied.KeyCount,
            Added = applied.Added,
            Updated = applied.Updated,
            Removed = applied.Removed,
            Reconciled = reconciled
        };
    }

    /// <summary>
    /// Afstemmer oprettelser og rotationer med ukendt udfald mod den nye kopi. Kører under servicens lease efter et komplet svar,
    /// og kun for handlinger, der startede før synkroniseringen. Intet gentages: KeyMaster finder kun ud af, hvad der skete.
    /// </summary>
    private async Task<int> ReconcileAsync(ServiceDto service, DateTime startedAt, CancellationToken cancellationToken)
    {
        var pending = (await keyMetadataEntryRepository.GetPendingAsync(service.Id, cancellationToken))
            .Where(x => x.PendingSince < startedAt)
            .ToList();
        if (pending.Count == 0)
        {
            return 0;
        }

        var keys = await remoteKeyRepository.GetByServiceAsync(service.Id, cancellationToken);
        var reconciled = 0;
        foreach (var entry in pending)
        {
            var since = entry.PendingSince!.Value - ClockSkew;
            if (entry.PendingOperation == KeyPendingOperation.Create)
            {
                await ReconcileCreateAsync(service, entry, keys, since, cancellationToken);
            }
            else
            {
                await ReconcileRolloverAsync(service, entry, keys, since, cancellationToken);
            }

            reconciled++;
        }

        return reconciled;
    }

    private async Task ReconcileCreateAsync(
        ServiceDto service, KeyMetadataEntryDto entry, List<RemoteKeyDto> keys, DateTime since, CancellationToken cancellationToken)
    {
        // Kandidater: nøgler med samme navn, oprettet efter handlingen startede, som KeyMaster ikke allerede kender.
        List<RemoteKeyDto> candidates = [];
        foreach (var key in keys.Where(x => x.State == RemoteKeyState.Present && x.Name == entry.PendingName && x.RemoteCreatedAt >= since))
        {
            if (await keyMetadataEntryRepository.GetByRemoteKeyAsync(key.Id, cancellationToken) is null)
            {
                candidates.Add(key);
            }
        }

        var name = entry.PendingName ?? string.Empty;
        if (candidates.Count == 1)
        {
            var key = candidates[0];
            await keyMetadataEntryRepository.LinkPendingCreateAsync(entry.Id, key.Id,
                "Oprettelsen blev udført, men servicen svarede ikke, så nøglens værdi blev aldrig vist. Rotér nøglen for at få en værdi, du kan se.",
                cancellationToken);
            await auditTrail.RecordAsync(KeyRecord(service, key.RemoteId.ToString(), key.Name, AuditResult.Success,
                $"Oprettelse med ukendt udfald: nøglen blev oprettet ({key.KeyPreview}). Værdien blev ikke vist, så nøglen skal roteres."),
                cancellationToken);
            return;
        }

        await keyMetadataEntryRepository.DeleteAsync(entry.Id, cancellationToken);
        await auditTrail.RecordAsync(candidates.Count == 0
            ? KeyRecord(service, null, name, AuditResult.Failure, "Oprettelse med ukendt udfald: nøglen blev ikke oprettet på servicen.")
            : KeyRecord(service, null, name, AuditResult.Unknown,
                $"Oprettelse med ukendt udfald: {candidates.Count} nye nøgler med samme navn. KeyMaster kan ikke afgøre, hvilken der er den rigtige. " +
                "Kontrollér dem på listen, og tilbagekald dem, der ikke bruges."),
            cancellationToken);
    }

    private async Task ReconcileRolloverAsync(
        ServiceDto service, KeyMetadataEntryDto entry, List<RemoteKeyDto> keys, DateTime since, CancellationToken cancellationToken)
    {
        var key = keys.FirstOrDefault(x => x.Id == entry.RemoteKeyId);
        string note;
        AuditResult result;
        if (key is null || key.State == RemoteKeyState.Removed)
        {
            note = "Nøglen findes ikke længere på servicen.";
            result = AuditResult.Unknown;
        }
        else if (key.RolledOverAt is { } rolledOver && rolledOver >= since)
        {
            note = entry.IsSystemKey
                ? "Rotationen blev udført, men den nye værdi blev ikke gemt. Overvågningsnøglen i secret store virker ikke længere. Rotér igen."
                : "Rotationen blev udført, men servicen svarede ikke, så den nye værdi blev aldrig vist. Den gamle værdi virker ikke længere. Rotér igen for at få en værdi, du kan se.";
            result = AuditResult.Success;
        }
        else
        {
            note = "Rotationen blev ikke udført. Den gamle værdi virker stadig.";
            result = AuditResult.Failure;
        }

        await keyMetadataEntryRepository.ResolvePendingAsync(entry.Id, note, cancellationToken);
        await auditTrail.RecordAsync(KeyRecord(service, key?.RemoteId.ToString(), key?.Name ?? "(ukendt nøgle)", result,
            $"Rotation med ukendt udfald: {note}"), cancellationToken);
    }

    /// <summary>Forbindelsen med Master Key fra secret store, eller en forklaring på, hvad der mangler.</summary>
    private async Task<(KeyControllerConnection? Connection, string? Missing)> ConnectAsync(ServiceDto service, CancellationToken cancellationToken)
    {
        var endpoint = service.Endpoints.FirstOrDefault(x => x.Kind == ServiceEndpointKind.KeyController && x.Enabled);
        if (endpoint is null || !Uri.TryCreate(endpoint.Url, UriKind.Absolute, out var url))
        {
            return (null, "Servicen har ingen KeyController-URL.");
        }

        var credential = service.CredentialFor(ServiceCredentialPurpose.Master);
        var masterKey = credential is null ? null : await secretRepository.RevealAsync(credential.SecretId, cancellationToken);
        if (string.IsNullOrEmpty(masterKey))
        {
            return (null, "Servicen har ingen Master Key i secret store. Gem den med Skift Master Key.");
        }

        var timeout = endpoint.TimeoutSeconds is > 0 and var seconds ? TimeSpan.FromSeconds(seconds) : (TimeSpan?)null;
        return (new KeyControllerConnection(url, masterKey, timeout), null);
    }

    private static RemoteKeySnapshotItemDto ToSnapshotItem(KeyDto key) => new()
    {
        RemoteId = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAt = key.ExpiresAt.AsUtc(),
        RolledOverAt = key.RolledOverAt.AsUtc(),
        RemoteCreatedAt = key.CreatedAt.AsUtc(),
        RemoteUpdatedAt = key.UpdatedAt.AsUtc()
    };

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static string Failure(KeyControllerResult result) => $"Udfald: {result.Outcome.GetDisplayName()}. {result.Message}";

    private static string Counts(ApplySnapshotResultDto applied) =>
        $"Nøgler: {applied.KeyCount} ({applied.Added} nye, {applied.Updated} ændrede, {applied.Removed} fjernede)";

    private static AuditRecord KeyRecord(ServiceDto service, string? keyId, string keyName, AuditResult result, string changes) => new()
    {
        Action = AuditActions.KeyReconciled,
        Result = result,
        TargetType = AuditTargets.ApiKey,
        TargetId = keyId,
        TargetName = keyName,
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment.GetDisplayName(),
        Changes = changes
    };

    private static AuditRecord Record(ServiceDto service, string action, AuditResult result, string changes) => new()
    {
        Action = action,
        Result = result,
        TargetType = AuditTargets.Service,
        TargetId = service.Id.ToString(),
        TargetName = $"{service.Name} ({service.Environment.GetDisplayName()})",
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment.GetDisplayName(),
        Changes = changes
    };
}
