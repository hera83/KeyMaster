using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Secrets;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Managers.KeySync;
using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.Consumers.Interfaces;
using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.KeyMetadataEntries.Interfaces;
using keymaster.Repositories.Leases.Interfaces;
using keymaster.Repositories.OutboxEvents.Dtos;
using keymaster.Repositories.OutboxEvents.Interfaces;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.RemoteKeys.Mappers;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Services.KeyController;
using keymaster.Services.KeyController.Dtos.Keys;
using keymaster.Services.KeyController.Interfaces;

namespace keymaster.Managers.Keys;

/// <summary>
/// Fælles API-nøgler på services og deres forbrugere. Alle ændringer på en service sker under servicens lease
/// (samme lease som synkroniseringen), efter nøglen er hentet igen fra servicen, så en ændret nøgle giver en konflikt
/// i stedet for at blive overskrevet. Kopien opdateres kun med servicens eget svar. Master Key hentes i secret store
/// lige før kaldet. Skriver selv i revisionsloggen ligesom KeySyncManager, så udfaldet altid står der, også ved ukendt udfald.
/// </summary>
public class KeyManager(
    IServiceRepository serviceRepository,
    IRemoteKeyRepository remoteKeyRepository,
    IKeyMetadataEntryRepository keyMetadataEntryRepository,
    IConsumerRepository consumerRepository,
    ILeaseRepository leaseRepository,
    ISecretRepository secretRepository,
    IKeyControllerService keyControllerService,
    IOutboxEventRepository outboxEventRepository,
    IAuditTrail auditTrail,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider,
    ILogger<KeyManager> logger) : IKeyManager
{
    /// <summary>Navnet på KeyMasters overvågningsnøgle på servicen.</summary>
    public const string MonitorKeyName = "KeyMaster overvågning";

    public const string MonitorKeyContactName = "KeyMaster";

    public const string MonitorKeyContactNote = "Bruges af KeyMaster til overvågning af REST og MCP. Roteres og tilbagekaldes fra KeyMaster.";

    /// <summary>Begrundelsen i revisionsloggen, når overvågningsnøglen skiftes med Skift overvågningsnøgle.</summary>
    public const string MonitorKeyChangeReason = "Skift af overvågningsnøglen";

    private const string BusyMessage = "En synkronisering eller en anden ændring af servicens nøgler kører lige nu. Prøv igen om lidt.";

    public async Task<KeyListDto> SearchAsync(SearchRemoteKeysDto search, CancellationToken cancellationToken = default) => new()
    {
        Keys = await remoteKeyRepository.SearchAsync(search, cancellationToken),
        PendingCreates = await keyMetadataEntryRepository.GetPendingCreatesAsync(search.Access, search.ServiceId, cancellationToken)
    };

    public async Task<KeyDetailsDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        var service = key is null ? null : await serviceRepository.GetByIdAsync(key.ServiceId, cancellationToken);
        if (key is null || service is null)
        {
            return null;
        }

        var metadata = await keyMetadataEntryRepository.GetByRemoteKeyAsync(id, cancellationToken);
        return new KeyDetailsDto
        {
            Key = key,
            Service = service,
            Metadata = metadata,
            Status = RemoteKeyMapper.StatusOf(key.State, key.IsActive, key.ExpiresAt, metadata?.PendingOperation, metadata?.RevokedAt, Now()),
            Contract = KeyControllerContract.Find(service.ContractVersion),
            BlockedReason = Blocked(service, key, metadata)?.Message
        };
    }

    public Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.GetByIdAsync(id, cancellationToken);

    public async Task<KeyFormOptionsDto> GetFormOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default) => new()
    {
        Services = [.. (await serviceRepository.GetSummariesAsync(cancellationToken))
            .Where(x => x.Status != ServiceStatus.Archived && access.Allows(x.Id, x.Environment))],
        Consumers = await consumerRepository.GetAllAsync(cancellationToken)
    };

    public async Task<KeyActionResultDto> CreateAsync(CreateKeyDto dto, CancellationToken cancellationToken = default)
    {
        var precheck = await serviceRepository.GetByIdAsync(dto.ServiceId, cancellationToken);
        if (precheck is null)
        {
            return Result(KeyActionStatus.NotFound, "Servicen findes ikke.");
        }
        if (dto.ExpiresAt <= Now())
        {
            return Result(KeyActionStatus.Invalid, "Udløbsdatoen skal ligge i fremtiden.", serviceId: dto.ServiceId);
        }

        return await WithLeaseAsync(dto.ServiceId, async () =>
        {
            var service = await serviceRepository.GetByIdAsync(dto.ServiceId, cancellationToken);
            if (service is null)
            {
                return Result(KeyActionStatus.NotFound, "Servicen findes ikke.");
            }
            if (ServiceBlocked(service, KeyControllerCapability.CreateKey) is { } blocked)
            {
                return Result(blocked.Status, blocked.Message, serviceId: service.Id);
            }
            if (await InvalidConsumerAsync(dto.ConsumerId, cancellationToken) is { } invalid)
            {
                return invalid;
            }

            var (connection, missing) = await ConnectAsync(service, cancellationToken);
            if (connection is null)
            {
                return Result(KeyActionStatus.NotConfigured, missing!, serviceId: service.Id);
            }

            var since = Now();
            var result = await keyControllerService.CreateKeyAsync(connection, new CreateKeyRequestDto
            {
                Name = dto.Name.Trim(),
                ContactName = Clean(dto.OwnerName),
                ContactNote = Clean(dto.Purpose),
                ExpiresAt = dto.ExpiresAt
            }, cancellationToken);

            var values = AuditChanges.Values(
                ("Navn", dto.Name.Trim()),
                ("Ansvarlig", Clean(dto.OwnerName)),
                ("Udløb", Expiry(dto.ExpiresAt)),
                ("Forbruger", await ConsumerNameAsync(dto.ConsumerId, cancellationToken)));

            if (result.Outcome == KeyControllerOutcome.UnknownOutcome)
            {
                await keyMetadataEntryRepository.AddPendingCreateAsync(service.Id, dto.Name.Trim(), since, ToMetadata(dto), cancellationToken);
                await auditTrail.RecordAsync(Record(service, AuditActions.KeyCreated, AuditResult.Unknown, null, dto.Name.Trim(),
                    $"{values}. Ukendt udfald: {result.Message}"), cancellationToken);
                logger.LogWarning("Key create on service {ServiceId} has unknown outcome", service.Id);
                return Result(KeyActionStatus.UnknownOutcome,
                    "Servicen svarede ikke, så det vides ikke, om nøglen blev oprettet. Den oprettes ikke igen automatisk. " +
                    "Synkronisér servicen: KeyMaster afstemmer derefter oprettelsen. Blev nøglen oprettet, skal den roteres, " +
                    "fordi værdien ikke blev vist.", serviceId: service.Id, outcome: result.Outcome, keyName: dto.Name.Trim());
            }
            if (!result.IsSuccess)
            {
                await auditTrail.RecordAsync(Record(service, AuditActions.KeyCreated, AuditResult.Failure, null, dto.Name.Trim(),
                    $"{values}. {Failure(result)}"), cancellationToken);
                return Result(KeyActionStatus.Failed, $"Servicen oprettede ikke nøglen. {Failure(result)}",
                    serviceId: service.Id, outcome: result.Outcome);
            }

            var issued = result.Value!;
            var key = await remoteKeyRepository.UpsertAsync(service.Id, ToSnapshotItem(issued), Now(), cancellationToken);
            await keyMetadataEntryRepository.SaveAsync(service.Id, key.Id, ToMetadata(dto), cancellationToken);
            await auditTrail.RecordAsync(Record(service, AuditActions.KeyCreated, AuditResult.Success, key.RemoteId.ToString(), key.Name,
                $"{values}; Preview: {key.KeyPreview}"), cancellationToken);

            return new KeyActionResultDto
            {
                Status = KeyActionStatus.Succeeded,
                Message = "Nøglen er oprettet. Den gælder for både REST og MCP.",
                KeyId = key.Id,
                ServiceId = service.Id,
                KeyName = key.Name,
                Outcome = result.Outcome,
                Secret = issued.Key
            };
        }, cancellationToken);
    }

    public async Task<KeyActionResultDto> UpdateAsync(Guid id, KeyFieldsDto dto, long expectedVersion, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }
        if (await InvalidConsumerAsync(dto.ConsumerId, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        // Rører brugeren ikke datoen, beholdes servicens eget tidspunkt, også når det ikke er ved midnat.
        if (displayTimeZone.ValidThrough(dto.ExpiresAt) == displayTimeZone.ValidThrough(key.ExpiresAt))
        {
            dto.ExpiresAt = key.ExpiresAt;
        }

        var remoteChanged = key.Name != dto.Name.Trim() ||
                            key.ContactName != Clean(dto.OwnerName) ||
                            key.ContactNote != Clean(dto.Purpose) ||
                            key.ExpiresAt != dto.ExpiresAt;
        if (!remoteChanged)
        {
            return await UpdateLocalAsync(key, dto, cancellationToken);
        }
        if (key.ExpiresAt != dto.ExpiresAt && dto.ExpiresAt <= Now())
        {
            return Result(KeyActionStatus.Invalid, "Udløbsdatoen skal ligge i fremtiden. Brug Deaktivér eller Tilbagekald for at stoppe nøglen.",
                key.Id, key.ServiceId, key.Name);
        }

        return await WithKeyAsync(key, KeyControllerCapability.UpdateKey, expectedVersion, async context =>
        {
            var current = context.Current;
            var result = await keyControllerService.UpdateKeyAsync(context.Connection, key.RemoteId, new UpdateKeyRequestDto
            {
                Name = dto.Name.Trim(),
                IsActive = current.IsActive,
                ContactName = Clean(dto.OwnerName),
                ContactNote = Clean(dto.Purpose),
                ExpiresAt = dto.ExpiresAt
            }, cancellationToken);

            var changes = AuditChanges.Describe(
                ("Navn", current.Name, dto.Name.Trim()),
                ("Ansvarlig", current.ContactName, Clean(dto.OwnerName)),
                ("Formål", current.ContactNote, Clean(dto.Purpose)),
                ("Udløb", Expiry(current.ExpiresAt.AsUtc()), Expiry(dto.ExpiresAt)),
                ("Forbruger", context.Metadata?.ConsumerName, await ConsumerNameAsync(dto.ConsumerId, cancellationToken)),
                ("E-mail", context.Metadata?.OwnerEmail, Clean(dto.OwnerEmail)),
                ("Sekundær e-mail", context.Metadata?.SecondaryEmail, Clean(dto.SecondaryEmail)),
                ("Noter", context.Metadata?.Notes, Clean(dto.Notes)));

            if (!result.IsSuccess)
            {
                return await UpdateFailedAsync(context, AuditActions.KeyUpdated, result, changes, null, cancellationToken);
            }

            var updated = await remoteKeyRepository.UpsertAsync(context.Service.Id, ToSnapshotItem(result.Value!), Now(), cancellationToken);
            await keyMetadataEntryRepository.SaveAsync(context.Service.Id, key.Id, ToMetadata(dto), cancellationToken);
            await auditTrail.RecordAsync(Record(context.Service, AuditActions.KeyUpdated, AuditResult.Success, key.RemoteId.ToString(), updated.Name,
                changes ?? "Ingen ændringer"), cancellationToken);
            return Result(KeyActionStatus.Succeeded, "Ændringerne er gemt på servicen.", key.Id, context.Service.Id, updated.Name, result.Outcome);
        }, cancellationToken);
    }

    public async Task<KeyActionResultDto> RenewAsync(Guid id, DateTime expiresAt, long expectedVersion, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }
        if (expiresAt <= Now())
        {
            return Result(KeyActionStatus.Invalid, "Den nye udløbsdato skal ligge i fremtiden.", key.Id, key.ServiceId, key.Name);
        }

        return await WithKeyAsync(key, KeyControllerCapability.UpdateKey, expectedVersion, async context =>
        {
            var current = context.Current;
            var result = await keyControllerService.UpdateKeyAsync(context.Connection, key.RemoteId, new UpdateKeyRequestDto
            {
                Name = current.Name,
                IsActive = current.IsActive,
                ContactName = current.ContactName,
                ContactNote = current.ContactNote,
                ExpiresAt = expiresAt
            }, cancellationToken);

            var changes = AuditChanges.Describe(("Udløb", Expiry(current.ExpiresAt.AsUtc()), Expiry(expiresAt)));
            if (!result.IsSuccess)
            {
                return await UpdateFailedAsync(context, AuditActions.KeyRenewed, result, changes, null, cancellationToken);
            }

            var updated = await remoteKeyRepository.UpsertAsync(context.Service.Id, ToSnapshotItem(result.Value!), Now(), cancellationToken);
            await auditTrail.RecordAsync(Record(context.Service, AuditActions.KeyRenewed, AuditResult.Success, key.RemoteId.ToString(), updated.Name,
                changes ?? "Ingen ændringer"), cancellationToken);
            await AddKeyEventAsync(OutboxEventType.KeyRenewed, context.Service, key.Id, updated.Name, updated.ExpiresAt, updated.ExpiryRevision,
                $"key:{key.Id:N}:{OutboxEventType.KeyRenewed}:{updated.ExpiryRevision}", cancellationToken);
            return Result(KeyActionStatus.Succeeded,
                $"Udløbet er fornyet til og med {displayTimeZone.ValidThrough(updated.ExpiresAt):dd.MM.yyyy} for både REST og MCP.",
                key.Id, context.Service.Id, updated.Name, result.Outcome);
        }, cancellationToken);
    }

    public async Task<KeyActionResultDto> SetActiveAsync(
        Guid id, bool active, string? reason, long expectedVersion, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }

        var action = active ? AuditActions.KeyReactivated : AuditActions.KeyDeactivated;
        return await WithKeyAsync(key, KeyControllerCapability.UpdateKey, expectedVersion, async context =>
        {
            var current = context.Current;
            if (current.IsActive == active)
            {
                await remoteKeyRepository.UpsertAsync(context.Service.Id, ToSnapshotItem(current), Now(), cancellationToken);
                return Result(KeyActionStatus.Succeeded, active ? "Nøglen er allerede aktiv." : "Nøglen er allerede deaktiveret.",
                    key.Id, context.Service.Id, current.Name);
            }

            var result = await keyControllerService.UpdateKeyAsync(context.Connection, key.RemoteId, new UpdateKeyRequestDto
            {
                Name = current.Name,
                IsActive = active,
                ContactName = current.ContactName,
                ContactNote = current.ContactNote,
                ExpiresAt = current.ExpiresAt.AsUtc()
            }, cancellationToken);

            var changes = AuditChanges.Describe(("Aktiv", AuditChanges.YesNo(current.IsActive), AuditChanges.YesNo(active)));
            if (!result.IsSuccess)
            {
                return await UpdateFailedAsync(context, action, result, changes, reason, cancellationToken);
            }

            var updated = await remoteKeyRepository.UpsertAsync(context.Service.Id, ToSnapshotItem(result.Value!), Now(), cancellationToken);
            var systemWarning = !active && context.Metadata?.IsSystemKey == true
                ? " Det er KeyMasters overvågningsnøgle, så overvågningen af REST og MCP virker ikke, før den aktiveres igen."
                : string.Empty;
            await auditTrail.RecordAsync(Record(context.Service, action, AuditResult.Success, key.RemoteId.ToString(), updated.Name,
                changes!, reason), cancellationToken);
            return Result(KeyActionStatus.Succeeded,
                (active ? "Nøglen er aktiv igen for både REST og MCP." : "Nøglen er deaktiveret for både REST og MCP.") + systemWarning,
                key.Id, context.Service.Id, updated.Name, result.Outcome);
        }, cancellationToken);
    }

    public async Task<KeyActionResultDto> RotateAsync(Guid id, string reason, long expectedVersion, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }

        return await WithKeyAsync(key, KeyControllerCapability.RolloverKey, expectedVersion,
            context => RolloverAsync(context.Service, context.Key, context.Metadata?.IsSystemKey == true, context.Connection, reason, cancellationToken),
            cancellationToken);
    }

    public async Task<KeyActionResultDto> RevokeAsync(Guid id, string reason, long expectedVersion, CancellationToken cancellationToken = default)
    {
        var key = await remoteKeyRepository.GetByIdAsync(id, cancellationToken);
        if (key is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }

        return await WithKeyAsync(key, KeyControllerCapability.DeleteKey, expectedVersion, async context =>
        {
            var isSystemKey = context.Metadata?.IsSystemKey == true;
            var result = await keyControllerService.DeleteKeyAsync(context.Connection, key.RemoteId, cancellationToken);
            if (result.Outcome == KeyControllerOutcome.NotFound)
            {
                return await RemovedOnServiceAsync(context, cancellationToken);
            }
            if (!result.IsSuccess)
            {
                var timedOut = result.Outcome is KeyControllerOutcome.Timeout or KeyControllerOutcome.TransportError;
                await auditTrail.RecordAsync(Record(context.Service, AuditActions.KeyRevoked, timedOut ? AuditResult.Unknown : AuditResult.Failure,
                    key.RemoteId.ToString(), key.Name, Failure(result), reason), cancellationToken);
                return Result(KeyActionStatus.Failed, timedOut
                        ? $"Servicen svarede ikke, så nøglen kan være slettet. Synkronisér servicen, og kontrollér nøglen. {Failure(result)}"
                        : $"Servicen slettede ikke nøglen. Den virker stadig. {Failure(result)}",
                    key.Id, context.Service.Id, key.Name, result.Outcome);
            }

            var now = Now();
            await remoteKeyRepository.MarkRemovedAsync(key.Id, now, cancellationToken);
            await keyMetadataEntryRepository.MarkRevokedAsync(context.Service.Id, key.Id, now, cancellationToken);
            var monitorRemoved = isSystemKey && await RemoveMonitorKeyAsync(context.Service.Id, cancellationToken);
            await AddKeyEventAsync(OutboxEventType.KeyRevoked, context.Service, key.Id, key.Name, key.ExpiresAt, key.ExpiryRevision,
                $"key:{key.Id:N}:{OutboxEventType.KeyRevoked}", cancellationToken);

            await auditTrail.RecordAsync(Record(context.Service, AuditActions.KeyRevoked, AuditResult.Success, key.RemoteId.ToString(), key.Name,
                $"Slettet permanent på servicen. Preview: {key.KeyPreview}" +
                (monitorRemoved ? ". Overvågningsnøglen er fjernet fra secret store." : string.Empty), reason), cancellationToken);
            return Result(KeyActionStatus.Succeeded,
                "Nøglen er tilbagekaldt og virker ikke længere for REST og MCP. Historikken er bevaret i KeyMaster." +
                (monitorRemoved ? " Den var KeyMasters overvågningsnøgle, så servicen har ingen overvågningsnøgle nu." : string.Empty),
                key.Id, context.Service.Id, key.Name, result.Outcome);
        }, cancellationToken);
    }

    /// <summary>
    /// Lægger en nøglehændelse i outboxen, så notifikationerne kan sende mails efter mailreglen. Payload har ingen
    /// hemmeligheder. Samme DedupKey gemmes kun én gang.
    /// </summary>
    private Task<bool> AddKeyEventAsync(
        OutboxEventType type, ServiceDto service, Guid keyId, string keyName, DateTime? expiresAt, int revision, string dedupKey,
        CancellationToken cancellationToken) =>
        outboxEventRepository.AddAsync(new CreateOutboxEventDto
        {
            Type = type,
            ServiceId = service.Id,
            RelatedId = keyId,
            DedupKey = dedupKey,
            OccurredAt = Now(),
            Payload = JsonSerializer.Serialize(new
            {
                type = type.ToString(),
                keyId,
                keyName,
                serviceId = service.Id,
                serviceName = service.Name,
                expiresAt,
                revision
            })
        }, cancellationToken);

    public async Task<MonitorKeyDto?> GetMonitorKeyAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var metadata = await keyMetadataEntryRepository.GetSystemKeyAsync(serviceId, cancellationToken);
        var key = metadata?.RemoteKeyId is { } remoteKeyId ? await remoteKeyRepository.GetByIdAsync(remoteKeyId, cancellationToken) : null;
        return key is null ? null : new MonitorKeyDto
        {
            KeyId = key.Id,
            Name = key.Name,
            KeyPreview = key.KeyPreview,
            Status = RemoteKeyMapper.StatusOf(key.State, key.IsActive, key.ExpiresAt, metadata!.PendingOperation, metadata.RevokedAt, Now()),
            ChangedAt = key.RolledOverAt ?? key.RemoteCreatedAt
        };
    }

    public async Task<KeyActionResultDto> ChangeMonitorKeyAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        if (await serviceRepository.GetByIdAsync(serviceId, cancellationToken) is null)
        {
            return Result(KeyActionStatus.NotFound, "Servicen findes ikke.");
        }

        return await WithLeaseAsync(serviceId, async () =>
        {
            var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
            if (service is null)
            {
                return Result(KeyActionStatus.NotFound, "Servicen findes ikke.");
            }

            // En tidligere oprettelse eller rotation uden svar kan have givet servicen en nøgle. Opret ikke en til, før den er afstemt.
            var current = await GetMonitorKeyAsync(service.Id, cancellationToken);
            var pendingCreate = (await keyMetadataEntryRepository.GetPendingAsync(service.Id, cancellationToken))
                .Any(x => x.RemoteKeyId is null && x.PendingName == MonitorKeyName);
            if (pendingCreate || current?.Status == KeyStatus.UnknownOutcome)
            {
                return Result(KeyActionStatus.Pending,
                    "En tidligere ændring af overvågningsnøglen fik ikke svar fra servicen. Synkronisér servicen, før nøglen skiftes igen, " +
                    "så der ikke opstår to overvågningsnøgler.", current?.KeyId, service.Id, current?.Name);
            }

            // KeyMasters egen nøgle roteres, så servicen kun har én overvågningsnøgle. Kan den ikke bruges, oprettes en ny.
            var rotate = current?.Status == KeyStatus.Active;
            if (ServiceBlocked(service, rotate ? KeyControllerCapability.RolloverKey : KeyControllerCapability.CreateKey) is { } blocked)
            {
                return Result(blocked.Status, blocked.Message, current?.KeyId, service.Id, current?.Name);
            }

            var (connection, missing) = await ConnectAsync(service, cancellationToken);
            if (connection is null)
            {
                return Result(KeyActionStatus.NotConfigured, missing!, current?.KeyId, service.Id, current?.Name);
            }

            if (rotate && await remoteKeyRepository.GetByIdAsync(current!.KeyId, cancellationToken) is { } key)
            {
                var rotated = await RolloverAsync(service, key, true, connection, MonitorKeyChangeReason, cancellationToken);
                if (rotated.Status != KeyActionStatus.Removed)
                {
                    return rotated;
                }

                current = null;
            }

            var previous = current switch
            {
                { Status: KeyStatus.Inactive or KeyStatus.Expired } =>
                    $" Den tidligere overvågningsnøgle ({current.Name}, {current.KeyPreview}) er {current.Status.GetDisplayName().ToLowerInvariant()} " +
                    "og bruges ikke længere. Tilbagekald den på fanen API-nøgler.",
                null when !rotate && service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null =>
                    " Den nøgle, der var sat i hånden, virker stadig på servicen, indtil den tilbagekaldes.",
                _ => string.Empty
            };
            return await CreateMonitorKeyAsync(service, connection, previous, cancellationToken);
        }, cancellationToken);
    }

    public Task<List<ConsumerListItemDto>> SearchConsumersAsync(ServiceAccessDto access, CancellationToken cancellationToken = default) =>
        consumerRepository.SearchAsync(access, cancellationToken);

    public Task<ConsumerDto?> GetConsumerAsync(Guid id, CancellationToken cancellationToken = default) =>
        consumerRepository.GetByIdAsync(id, cancellationToken);

    public Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> CreateConsumerAsync(SaveConsumerDto dto, CancellationToken cancellationToken = default) =>
        consumerRepository.CreateAsync(dto, cancellationToken);

    public Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> UpdateConsumerAsync(
        Guid id, SaveConsumerDto dto, CancellationToken cancellationToken = default) =>
        consumerRepository.UpdateAsync(id, dto, cancellationToken);

    public Task<bool> DeleteConsumerAsync(Guid id, CancellationToken cancellationToken = default) =>
        consumerRepository.DeleteAsync(id, cancellationToken);

    /// <summary>
    /// Giver nøglen en ny værdi på servicen. Kaldes under servicens lease med en forbindelse. For overvågningsnøglen gemmes
    /// den nye værdi i secret store og returneres ikke. Ellers returneres den til engangsvisningen.
    /// </summary>
    private async Task<KeyActionResultDto> RolloverAsync(
        ServiceDto service, RemoteKeyDto key, bool isSystemKey, KeyControllerConnection connection, string reason, CancellationToken cancellationToken)
    {
        var since = Now();
        var result = await keyControllerService.RolloverKeyAsync(connection, key.RemoteId, cancellationToken);

        if (result.Outcome == KeyControllerOutcome.UnknownOutcome)
        {
            await keyMetadataEntryRepository.SetPendingRolloverAsync(service.Id, key.Id, since, cancellationToken);
            await auditTrail.RecordAsync(Record(service, AuditActions.KeyRotated, AuditResult.Unknown, key.RemoteId.ToString(), key.Name,
                $"Ukendt udfald: {result.Message}", reason), cancellationToken);
            logger.LogWarning("Key rollover on service {ServiceId} has unknown outcome", service.Id);
            return Result(KeyActionStatus.UnknownOutcome,
                "Servicen svarede ikke, så det vides ikke, om nøglen blev roteret. Den gamle værdi kan være holdt op med at virke. " +
                "Rotationen gentages ikke automatisk. Synkronisér servicen: KeyMaster afstemmer derefter rotationen.",
                key.Id, service.Id, key.Name, result.Outcome);
        }
        if (result.Outcome == KeyControllerOutcome.NotFound)
        {
            return await RemovedOnServiceAsync(service, key, cancellationToken);
        }
        if (!result.IsSuccess)
        {
            await auditTrail.RecordAsync(Record(service, AuditActions.KeyRotated, AuditResult.Failure, key.RemoteId.ToString(), key.Name,
                Failure(result), reason), cancellationToken);
            return Result(KeyActionStatus.Failed, $"Servicen roterede ikke nøglen. Den gamle værdi virker stadig. {Failure(result)}",
                key.Id, service.Id, key.Name, result.Outcome);
        }

        var issued = result.Value!;
        var updated = await remoteKeyRepository.UpsertAsync(service.Id, ToSnapshotItem(issued), Now(), cancellationToken);
        await keyMetadataEntryRepository.ClearOutcomeNoteAsync(key.Id, cancellationToken);
        if (isSystemKey)
        {
            await StoreMonitorKeyAsync(service.Id, issued.Key!.Reveal(), cancellationToken);
        }

        await auditTrail.RecordAsync(Record(service, AuditActions.KeyRotated, AuditResult.Success, key.RemoteId.ToString(), updated.Name,
            (AuditChanges.Describe(("Preview", key.KeyPreview, updated.KeyPreview)) ?? "Ny værdi") +
            (isSystemKey ? ". Overvågningsnøglen i secret store er opdateret." : string.Empty), reason), cancellationToken);

        return new KeyActionResultDto
        {
            Status = KeyActionStatus.Succeeded,
            Message = isSystemKey
                ? "Overvågningsnøglen er skiftet. Den nye værdi er gemt krypteret i KeyMaster, og den gamle virker ikke længere. " +
                  "Overvågningen bruger den nye nøgle fra næste måling."
                : "Nøglen er roteret. Den gamle værdi virker ikke længere for REST og MCP.",
            KeyId = key.Id,
            ServiceId = service.Id,
            KeyName = updated.Name,
            Outcome = result.Outcome,
            Secret = isSystemKey ? null : issued.Key
        };
    }

    /// <summary>
    /// Opretter "KeyMaster overvågning" på servicen, gemmer værdien som servicens overvågningsnøgle og markerer nøglen som
    /// systemnøgle. Kaldes under servicens lease med en forbindelse. <paramref name="previous"/> forklarer, hvad der sker med den gamle.
    /// </summary>
    private async Task<KeyActionResultDto> CreateMonitorKeyAsync(
        ServiceDto service, KeyControllerConnection connection, string previous, CancellationToken cancellationToken)
    {
        var since = Now();
        var result = await keyControllerService.CreateKeyAsync(connection, new CreateKeyRequestDto
        {
            Name = MonitorKeyName,
            ContactName = MonitorKeyContactName,
            ContactNote = MonitorKeyContactNote
        }, cancellationToken);

        if (result.Outcome == KeyControllerOutcome.UnknownOutcome)
        {
            await keyMetadataEntryRepository.AddPendingCreateAsync(service.Id, MonitorKeyName, since, new SaveKeyMetadataDto
            {
                Notes = "Overvågningsnøgle, som KeyMaster forsøgte at oprette. Værdien blev ikke gemt."
            }, cancellationToken);
            await auditTrail.RecordAsync(ServiceRecord(service, AuditActions.ServiceMonitorKeyCreated, AuditResult.Unknown,
                $"Ukendt udfald: {result.Message}"), cancellationToken);
            return Result(KeyActionStatus.UnknownOutcome,
                "Servicen svarede ikke, så det vides ikke, om overvågningsnøglen blev oprettet. Den oprettes ikke igen automatisk. " +
                "Synkronisér servicen, og tilbagekald en evt. oprettet nøgle, før du prøver igen.",
                serviceId: service.Id, outcome: result.Outcome, keyName: MonitorKeyName);
        }
        if (!result.IsSuccess)
        {
            await auditTrail.RecordAsync(ServiceRecord(service, AuditActions.ServiceMonitorKeyCreated, AuditResult.Failure, Failure(result)),
                cancellationToken);
            return Result(KeyActionStatus.Failed, $"Servicen oprettede ikke overvågningsnøglen. {Failure(result)}",
                serviceId: service.Id, outcome: result.Outcome);
        }

        var issued = result.Value!;
        await StoreMonitorKeyAsync(service.Id, issued.Key!.Reveal(), cancellationToken);
        var key = await remoteKeyRepository.UpsertAsync(service.Id, ToSnapshotItem(issued), Now(), cancellationToken);
        await keyMetadataEntryRepository.SetSystemKeyAsync(service.Id, key.Id, cancellationToken);
        await auditTrail.RecordAsync(ServiceRecord(service, AuditActions.ServiceMonitorKeyCreated, AuditResult.Success,
            $"Nøgle: {key.Name} ({key.KeyPreview}). Værdien er gemt i secret store.{previous}"), cancellationToken);

        return Result(KeyActionStatus.Succeeded,
            "Overvågningsnøglen er oprettet på servicen og gemt krypteret i KeyMaster. Værdien vises ikke. " +
            "Overvågningen bruger den fra næste måling." + previous,
            key.Id, service.Id, key.Name, result.Outcome);
    }

    /// <summary>Det, en handling på en eksisterende nøgle har brug for, når nøglen er hentet igen fra servicen.</summary>
    private sealed record KeyContext(
        ServiceDto Service, RemoteKeyDto Key, KeyMetadataEntryDto? Metadata, KeyControllerConnection Connection, KeyDto Current);

    /// <summary>
    /// Fælles forløb for handlinger på en eksisterende nøgle: lease, kontrol af service, kontrakt og nøglens tilstand,
    /// forbindelse, nøglen hentet igen fra servicen og sammenlignet med den viste version. Først derefter kaldes handlingen.
    /// </summary>
    private Task<KeyActionResultDto> WithKeyAsync(
        RemoteKeyDto key, KeyControllerCapability capability, long expectedVersion,
        Func<KeyContext, Task<KeyActionResultDto>> action, CancellationToken cancellationToken) =>
        WithLeaseAsync(key.ServiceId, async () =>
        {
            var current = await remoteKeyRepository.GetByIdAsync(key.Id, cancellationToken);
            var service = current is null ? null : await serviceRepository.GetByIdAsync(current.ServiceId, cancellationToken);
            if (current is null || service is null)
            {
                return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
            }

            var metadata = await keyMetadataEntryRepository.GetByRemoteKeyAsync(current.Id, cancellationToken);
            if (ServiceBlocked(service, capability) is { } serviceBlocked)
            {
                return Result(serviceBlocked.Status, serviceBlocked.Message, current.Id, service.Id, current.Name);
            }
            if (KeyBlocked(current, metadata) is { } keyBlocked)
            {
                return Result(keyBlocked.Status, keyBlocked.Message, current.Id, service.Id, current.Name);
            }
            if (current.RemoteUpdatedAt.AsUtc().Ticks != expectedVersion)
            {
                return Result(KeyActionStatus.Conflict,
                    "Nøglen er ændret, siden siden blev vist. Siden viser nu de nye værdier. Kontrollér dem, og gentag handlingen.",
                    current.Id, service.Id, current.Name);
            }

            var (connection, missing) = await ConnectAsync(service, cancellationToken);
            if (connection is null)
            {
                return Result(KeyActionStatus.NotConfigured, missing!, current.Id, service.Id, current.Name);
            }

            var fetched = await keyControllerService.GetKeyAsync(connection, current.RemoteId, cancellationToken);
            if (fetched.Outcome == KeyControllerOutcome.NotFound)
            {
                await remoteKeyRepository.MarkRemovedAsync(current.Id, Now(), cancellationToken);
                return Result(KeyActionStatus.Removed,
                    "Nøglen findes ikke længere på servicen. KeyMaster har markeret den som fjernet og bevaret historikken.",
                    current.Id, service.Id, current.Name, fetched.Outcome);
            }
            if (!fetched.IsSuccess)
            {
                return Result(KeyActionStatus.Failed, $"Nøglen kunne ikke hentes fra servicen, så intet er ændret. {Failure(fetched)}",
                    current.Id, service.Id, current.Name, fetched.Outcome);
            }

            var remote = fetched.Value!;
            if (remote.UpdatedAt.AsUtc().Ticks != expectedVersion)
            {
                // Ændret direkte på servicen siden seneste synkronisering: opdatér kopien og lad brugeren se de nye værdier.
                await remoteKeyRepository.UpsertAsync(service.Id, ToSnapshotItem(remote), Now(), cancellationToken);
                return Result(KeyActionStatus.Conflict,
                    "Nøglen er ændret på servicen, siden siden blev vist. Siden viser nu de nye værdier. Kontrollér dem, og gentag handlingen.",
                    current.Id, service.Id, remote.Name, fetched.Outcome);
            }

            return await action(new KeyContext(service, current, metadata, connection, remote));
        }, cancellationToken);

    private async Task<KeyActionResultDto> WithLeaseAsync(
        Guid serviceId, Func<Task<KeyActionResultDto>> action, CancellationToken cancellationToken)
    {
        var owner = Guid.NewGuid().ToString("N");
        var leaseName = KeySyncManager.LeaseName(serviceId);
        if (!await leaseRepository.TryAcquireAsync(leaseName, owner, KeySyncManager.LeaseDuration, cancellationToken))
        {
            return Result(KeyActionStatus.Busy, BusyMessage, serviceId: serviceId);
        }

        try
        {
            return await action();
        }
        finally
        {
            await leaseRepository.ReleaseAsync(leaseName, owner, CancellationToken.None);
        }
    }

    private async Task<KeyActionResultDto> UpdateLocalAsync(RemoteKeyDto key, KeyFieldsDto dto, CancellationToken cancellationToken)
    {
        var service = await serviceRepository.GetByIdAsync(key.ServiceId, cancellationToken);
        if (service is null)
        {
            return Result(KeyActionStatus.NotFound, "Nøglen findes ikke.");
        }
        if (service.Status == ServiceStatus.Archived)
        {
            return Result(KeyActionStatus.InvalidStatus, "Servicen er arkiveret, så dens nøgler kan ikke rettes.", key.Id, service.Id, key.Name);
        }

        var before = await keyMetadataEntryRepository.GetByRemoteKeyAsync(key.Id, cancellationToken);
        await keyMetadataEntryRepository.SaveAsync(service.Id, key.Id, ToMetadata(dto), cancellationToken);
        var changes = AuditChanges.Describe(
            ("Forbruger", before?.ConsumerName, await ConsumerNameAsync(dto.ConsumerId, cancellationToken)),
            ("E-mail", before?.OwnerEmail, Clean(dto.OwnerEmail)),
            ("Sekundær e-mail", before?.SecondaryEmail, Clean(dto.SecondaryEmail)),
            ("Noter", before?.Notes, Clean(dto.Notes)));
        await auditTrail.RecordAsync(Record(service, AuditActions.KeyUpdated, AuditResult.Success, key.RemoteId.ToString(), key.Name,
            (changes ?? "Ingen ændringer") + ". Kun KeyMasters egne felter. Servicen er ikke kontaktet."), cancellationToken);
        return Result(KeyActionStatus.Succeeded, "Ændringerne er gemt i KeyMaster. Servicen skulle ikke ændres.", key.Id, service.Id, key.Name);
    }

    private async Task<KeyActionResultDto> UpdateFailedAsync(
        KeyContext context, string action, KeyControllerResult result, string? changes, string? reason, CancellationToken cancellationToken)
    {
        if (result.Outcome == KeyControllerOutcome.NotFound)
        {
            return await RemovedOnServiceAsync(context, cancellationToken);
        }

        var timedOut = result.Outcome is KeyControllerOutcome.Timeout or KeyControllerOutcome.TransportError;
        await auditTrail.RecordAsync(Record(context.Service, action, timedOut ? AuditResult.Unknown : AuditResult.Failure,
            context.Key.RemoteId.ToString(), context.Key.Name, $"{changes}. {Failure(result)}", reason), cancellationToken);
        return Result(KeyActionStatus.Failed, timedOut
                ? $"Servicen svarede ikke, så ændringen kan være udført. Synkronisér servicen, og kontrollér nøglen. {Failure(result)}"
                : $"Servicen gemte ikke ændringen. {Failure(result)}",
            context.Key.Id, context.Service.Id, context.Key.Name, result.Outcome);
    }

    private Task<KeyActionResultDto> RemovedOnServiceAsync(KeyContext context, CancellationToken cancellationToken) =>
        RemovedOnServiceAsync(context.Service, context.Key, cancellationToken);

    private async Task<KeyActionResultDto> RemovedOnServiceAsync(ServiceDto service, RemoteKeyDto key, CancellationToken cancellationToken)
    {
        await remoteKeyRepository.MarkRemovedAsync(key.Id, Now(), cancellationToken);
        return Result(KeyActionStatus.Removed,
            "Nøglen findes ikke længere på servicen. KeyMaster har markeret den som fjernet og bevaret historikken.",
            key.Id, service.Id, key.Name, KeyControllerOutcome.NotFound);
    }

    /// <summary>Hvorfor servicens nøgler ikke kan ændres med handlingen, eller null.</summary>
    private static (KeyActionStatus Status, string Message)? ServiceBlocked(ServiceDto service, KeyControllerCapability capability)
    {
        if (service.Status != ServiceStatus.Active)
        {
            return (KeyActionStatus.InvalidStatus, service.Status switch
            {
                ServiceStatus.Draft => "Servicen er en kladde. Test Master Key på fanen KeyController, før nøgler ændres.",
                ServiceStatus.Paused => "Servicen er pauset. Genoptag den, før nøgler ændres.",
                _ => "Servicen er arkiveret, så dens nøgler kan ikke ændres."
            });
        }

        var contract = KeyControllerContract.Find(service.ContractVersion);
        if (contract is null)
        {
            return (KeyActionStatus.NotSupported,
                $"KeyMaster kender ikke servicens kontrakt ({service.ContractVersion}), så nøglerne kan kun ses. Intet er sendt til servicen.");
        }
        if (!contract.Supports(capability))
        {
            return (KeyActionStatus.NotSupported,
                $"Servicens kontrakt ({contract.DisplayName}) understøtter ikke {capability.GetDisplayName().ToLowerInvariant()}.");
        }

        return null;
    }

    private static (KeyActionStatus Status, string Message)? KeyBlocked(RemoteKeyDto key, KeyMetadataEntryDto? metadata)
    {
        if (metadata?.RevokedAt is not null)
        {
            return (KeyActionStatus.Removed, "Nøglen er tilbagekaldt og kan ikke ændres.");
        }
        if (key.State == RemoteKeyState.Removed)
        {
            return (KeyActionStatus.Removed, "Nøglen findes ikke længere på servicen og kan ikke ændres.");
        }
        if (metadata?.PendingOperation is not null)
        {
            return (KeyActionStatus.Pending,
                $"En {metadata.PendingOperation.Value.GetDisplayName().ToLowerInvariant()} af nøglen har ukendt udfald. Synkronisér servicen, før nøglen ændres igen.");
        }

        return null;
    }

    private static (KeyActionStatus Status, string Message)? Blocked(ServiceDto service, RemoteKeyDto key, KeyMetadataEntryDto? metadata) =>
        ServiceBlocked(service, KeyControllerCapability.GetKey) ?? KeyBlocked(key, metadata);

    private async Task<KeyActionResultDto?> InvalidConsumerAsync(Guid? consumerId, CancellationToken cancellationToken) =>
        consumerId is { } id && await consumerRepository.GetByIdAsync(id, cancellationToken) is null
            ? Result(KeyActionStatus.Invalid, "Forbrugeren findes ikke. Vælg en anden, eller opret den under Forbrugere.")
            : null;

    private async Task<string?> ConsumerNameAsync(Guid? consumerId, CancellationToken cancellationToken) =>
        consumerId is { } id ? (await consumerRepository.GetByIdAsync(id, cancellationToken))?.Name : null;

    /// <summary>Gemmer overvågningsnøglens værdi i secret store som servicens overvågningsnøgle (samme logik som ServiceManager).</summary>
    private async Task StoreMonitorKeyAsync(Guid serviceId, string value, CancellationToken cancellationToken)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        var credential = service?.CredentialFor(ServiceCredentialPurpose.Monitor);
        if (credential is not null && await secretRepository.ReplaceAsync(credential.SecretId, value, cancellationToken) is not null)
        {
            await serviceRepository.MarkCredentialRotatedAsync(serviceId, ServiceCredentialPurpose.Monitor, cancellationToken);
            return;
        }

        var secret = await secretRepository.CreateAsync(new CreateSecretDto { Purpose = SecretPurposes.ServiceMonitorKey, Value = value }, cancellationToken);
        if (credential is not null)
        {
            await serviceRepository.RemoveCredentialAsync(serviceId, ServiceCredentialPurpose.Monitor, cancellationToken);
        }
        if (!await serviceRepository.AddCredentialAsync(serviceId, ServiceCredentialPurpose.Monitor, secret.Id, cancellationToken))
        {
            await secretRepository.DeleteAsync(secret.Id, cancellationToken);
        }
    }

    private async Task<bool> RemoveMonitorKeyAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        var secretId = await serviceRepository.RemoveCredentialAsync(serviceId, ServiceCredentialPurpose.Monitor, cancellationToken);
        if (secretId is null)
        {
            return false;
        }

        await secretRepository.DeleteAsync(secretId.Value, cancellationToken);
        return true;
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

    private static SaveKeyMetadataDto ToMetadata(KeyFieldsDto dto) => new()
    {
        ConsumerId = dto.ConsumerId,
        OwnerEmail = Clean(dto.OwnerEmail),
        SecondaryEmail = Clean(dto.SecondaryEmail),
        Notes = Clean(dto.Notes)
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private string Expiry(DateTime? expiresAt) =>
        displayTimeZone.ValidThrough(expiresAt) is { } date ? $"til og med {date:dd.MM.yyyy}" : "intet udløb";

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static string Failure(KeyControllerResult result) => $"Udfald: {result.Outcome.GetDisplayName()}. {result.Message}".TrimEnd();

    private static KeyActionResultDto Result(
        KeyActionStatus status, string message, Guid? keyId = null, Guid? serviceId = null, string? keyName = null,
        KeyControllerOutcome? outcome = null) => new()
    {
        Status = status,
        Message = message,
        KeyId = keyId,
        ServiceId = serviceId,
        KeyName = keyName,
        Outcome = outcome
    };

    private static AuditRecord Record(
        ServiceDto service, string action, AuditResult result, string? keyId, string keyName, string changes, string? reason = null) => new()
    {
        Action = action,
        Result = result,
        TargetType = AuditTargets.ApiKey,
        TargetId = keyId,
        TargetName = keyName,
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment.GetDisplayName(),
        Changes = changes,
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
    };

    private static AuditRecord ServiceRecord(ServiceDto service, string action, AuditResult result, string changes) => new()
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
