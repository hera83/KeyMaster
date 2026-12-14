using System.Security.Cryptography;
using System.Text;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Secrets;
using keymaster.Infrastructure.Time;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Mail.Interfaces;
using keymaster.Repositories.EmailTemplates.Dtos;
using keymaster.Repositories.EmailTemplates.Interfaces;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.SmtpConfigurations.Dtos;
using keymaster.Repositories.SmtpConfigurations.Interfaces;
using keymaster.Services.Smtp.Dtos.Send;
using keymaster.Services.Smtp.Interfaces;

namespace keymaster.Managers.Mail;

public class MailManager(
    ISmtpConfigurationRepository smtpConfigurationRepository,
    IEmailTemplateRepository emailTemplateRepository,
    INotificationJobRepository notificationJobRepository,
    ISecretRepository secretRepository,
    IServiceRepository serviceRepository,
    ISmtpService smtpService,
    IAuditTrail auditTrail,
    MailSettings mailSettings,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider,
    ILogger<MailManager> logger) : IMailManager
{
    public const string AppName = "KeyMaster";
    public const string Provider = "smtp";
    public const int MaxPasswordLength = 500;
    public const int MaxDedupKeyLength = 160;

    /// <summary>Mails til samme modtager med samme DedupKey sendes kun én gang. Modtageren indgår som hash, så nøglen har fast længde.</summary>
    public static string RecipientDedupKey(string dedupKey, string recipient) =>
        $"{dedupKey}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipient.Trim().ToLowerInvariant())))[..16]}";

    public async Task<SmtpSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await smtpConfigurationRepository.GetAsync(cancellationToken);
        return configuration is null
            ? new SmtpSettingsDto()
            : new SmtpSettingsDto
            {
                Host = configuration.Host,
                Port = configuration.Port,
                Security = configuration.Security,
                UserName = configuration.UserName,
                HasPassword = configuration.PasswordSecretId is not null,
                SenderAddress = configuration.SenderAddress,
                SenderName = configuration.SenderName,
                IsConfigured = configuration.IsConfigured,
                ConcurrencyStamp = configuration.ConcurrencyStamp,
                UpdatedAt = configuration.UpdatedAt
            };
    }

    public async Task<MailActionResultDto> SaveSettingsAsync(SaveSmtpSettingsDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default)
    {
        var host = dto.Host.Trim().TrimEnd('.').ToLowerInvariant();
        var userName = string.IsNullOrWhiteSpace(dto.UserName) ? null : dto.UserName.Trim();
        var senderAddress = dto.SenderAddress.Trim();
        var senderName = string.IsNullOrWhiteSpace(dto.SenderName) ? null : MailHeaderHelper.Clean(dto.SenderName);
        var newPassword = string.IsNullOrEmpty(dto.NewPassword) ? null : dto.NewPassword;

        var current = await smtpConfigurationRepository.GetAsync(cancellationToken);
        if (current?.ConcurrencyStamp != expectedStamp)
        {
            return MailActionResultDto.Of(MailActionResult.Concurrency);
        }

        var hasPassword = newPassword is not null || (current?.PasswordSecretId is not null && !dto.RemovePassword);
        var invalid = ValidateSettings(host, dto.Port, dto.Security, userName, newPassword, hasPassword, senderAddress, senderName);
        if (invalid is not null)
        {
            return invalid;
        }

        // Adgangskoden følger brugernavnet: uden brugernavn er der ingen login og derfor ingen adgangskode.
        var keepPassword = userName is not null && hasPassword;
        Guid? createdSecretId = null;
        var passwordSecretId = keepPassword ? current?.PasswordSecretId : null;
        if (keepPassword && newPassword is not null && passwordSecretId is null)
        {
            // Ny hemmelighed gemmes først, så konfigurationen aldrig peger på en hemmelighed, der ikke findes.
            var secret = await secretRepository.CreateAsync(new CreateSecretDto { Purpose = SecretPurposes.SmtpPassword, Value = newPassword }, cancellationToken);
            createdSecretId = passwordSecretId = secret.Id;
        }

        var (result, saved) = await smtpConfigurationRepository.SaveAsync(new SaveSmtpConfigurationDto
        {
            Host = host,
            Port = dto.Port,
            Security = dto.Security,
            UserName = userName,
            PasswordSecretId = passwordSecretId,
            SenderAddress = senderAddress,
            SenderName = senderName
        }, expectedStamp, cancellationToken);

        if (result == SaveSmtpConfigurationResult.Concurrency || saved is null)
        {
            if (createdSecretId is { } orphan)
            {
                await secretRepository.DeleteAsync(orphan, cancellationToken);
            }

            return MailActionResultDto.Of(MailActionResult.Concurrency);
        }

        string? passwordChange = null;
        if (keepPassword && newPassword is not null && createdSecretId is null && passwordSecretId is { } existing)
        {
            await secretRepository.ReplaceAsync(existing, newPassword, cancellationToken);
            passwordChange = "ændret";
        }
        else if (createdSecretId is not null)
        {
            passwordChange = "tilføjet";
        }
        else if (!keepPassword && current?.PasswordSecretId is { } removed)
        {
            await secretRepository.DeleteAsync(removed, cancellationToken);
            passwordChange = "fjernet";
        }

        var changes = current is null
            ? AuditChanges.Values(
                ("Vært", saved.Host), ("Port", saved.Port.ToString()), ("Sikkerhed", saved.Security.GetDisplayName()),
                ("Brugernavn", saved.UserName), ("Afsender", saved.SenderAddress), ("Afsendernavn", saved.SenderName),
                ("Adgangskoden", saved.PasswordSecretId is null ? "ingen" : "gemt"))
            : AuditChanges.Describe(
                ("Vært", current.Host, saved.Host),
                ("Port", current.Port.ToString(), saved.Port.ToString()),
                ("Sikkerhed", current.Security.GetDisplayName(), saved.Security.GetDisplayName()),
                ("Brugernavn", current.UserName, saved.UserName),
                ("Afsender", current.SenderAddress, saved.SenderAddress),
                ("Afsendernavn", current.SenderName, saved.SenderName));
        if (current is not null && passwordChange is not null)
        {
            // "Adgangskoden" og ikke "Adgangskode:", som SecretRedactor ville skjule i revisionsloggen.
            changes = changes is null ? $"Adgangskoden: {passwordChange}" : $"{changes}; Adgangskoden: {passwordChange}";
        }

        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.SmtpSettingsChanged,
            TargetType = AuditTargets.SmtpConfiguration,
            TargetId = saved.Id.ToString(),
            TargetName = $"{saved.Host}:{saved.Port}",
            Changes = changes ?? "Ingen ændringer"
        }, cancellationToken);

        return MailActionResultDto.Of(MailActionResult.Success);
    }

    public Task<List<EmailTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default) =>
        emailTemplateRepository.GetAllAsync(cancellationToken);

    public Task<EmailTemplateDto?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) =>
        emailTemplateRepository.GetByIdAsync(id, cancellationToken);

    public async Task<MailActionResultDto> UpdateTemplateAsync(Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        var current = await emailTemplateRepository.GetByIdAsync(id, cancellationToken);
        if (current is null)
        {
            return MailActionResultDto.Of(MailActionResult.NotFound);
        }

        var subject = dto.Subject.Trim();
        var body = dto.Body.ReplaceLineEndings("\n").Trim('\n');
        var errors = EmailRenderer.Validate(current.Type, subject, body);
        if (errors.Count > 0)
        {
            return MailActionResultDto.Invalid(errors[0].Field, errors[0].Message);
        }

        var (result, saved) = await emailTemplateRepository.UpdateAsync(id, new UpdateEmailTemplateDto { Subject = subject, Body = body }, expectedStamp, cancellationToken);
        switch (result)
        {
            case UpdateEmailTemplateResult.NotFound:
                return MailActionResultDto.Of(MailActionResult.NotFound);
            case UpdateEmailTemplateResult.Concurrency:
                return MailActionResultDto.Of(MailActionResult.Concurrency);
        }

        var changes = AuditChanges.Describe(
            ("Emne", current.Subject, saved!.Subject),
            ("Indhold", current.Body == saved.Body ? null : "før", current.Body == saved.Body ? null : "ændret"),
            ("Version", current.Version.ToString(), saved.Version.ToString()));
        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.EmailTemplateUpdated,
            TargetType = AuditTargets.EmailTemplate,
            TargetId = saved.Id.ToString(),
            TargetName = saved.Type.GetDisplayName(),
            Changes = changes
        }, cancellationToken);

        return MailActionResultDto.Of(MailActionResult.Success);
    }

    public (RenderedEmailDto Preview, List<(string Field, string Message)> Errors) Preview(EmailTemplateType type, string? subject, string? body)
    {
        var errors = EmailRenderer.Validate(type, subject, body);
        var preview = EmailRenderer.Render(subject ?? string.Empty, (body ?? string.Empty).ReplaceLineEndings("\n"), EmailTemplateCatalog.Samples(type));
        return (preview, errors);
    }

    public async Task<EnqueueMailResultDto> EnqueueAsync(EnqueueMailDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.DedupKey is { Length: > MaxDedupKeyLength })
        {
            throw new ArgumentException($"DedupKey må højst være {MaxDedupKeyLength} tegn.", nameof(dto));
        }

        var template = await emailTemplateRepository.GetByTypeAsync(dto.Type, cancellationToken)
            ?? throw new InvalidOperationException($"Skabelonen {dto.Type} findes ikke. Den seedes ved opstart.");

        var values = new Dictionary<string, string?>(dto.Values, StringComparer.Ordinal)
        {
            ["appName"] = AppName,
            ["link"] = dto.LinkPath is null ? null : mailSettings.Link(dto.LinkPath)
        };
        var rendered = EmailRenderer.Render(template.Subject, template.Body, values);

        var (valid, invalid) = EmailListHelper.Parse(string.Join("\n", dto.Recipients));
        var result = new EnqueueMailResultDto { Invalid = invalid };
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var recipient in valid.Where(x => x.Length <= NotificationJobConfiguration.RecipientLength))
        {
            var (change, _) = await notificationJobRepository.EnqueueAsync(new CreateNotificationJobDto
            {
                Source = dto.Source,
                TemplateType = template.Type,
                TemplateVersion = template.Version,
                Recipient = recipient,
                Subject = rendered.Subject,
                TextBody = rendered.TextBody,
                HtmlBody = rendered.HtmlBody,
                ServiceId = dto.ServiceId,
                RelatedId = dto.RelatedId,
                ExpiryRevision = dto.ExpiryRevision,
                DedupKey = dto.DedupKey is null ? null : RecipientDedupKey(dto.DedupKey, recipient),
                DueAt = dto.DueAt ?? now,
                MaxAttempts = MailSettings.MaxAttempts
            }, cancellationToken);

            if (change == NotificationJobChangeResult.Duplicate)
            {
                result.Duplicates++;
            }
            else
            {
                result.Enqueued++;
            }
        }

        result.Invalid.AddRange(valid.Where(x => x.Length > NotificationJobConfiguration.RecipientLength));
        return result;
    }

    public async Task<MailQueueListDto> SearchAsync(ServiceAccessDto access, SearchNotificationJobsDto search, CancellationToken cancellationToken = default)
    {
        search.VisibleServiceIds = access.AllServices ? null : await serviceRepository.GetVisibleIdsAsync(access, cancellationToken);
        var configuration = await smtpConfigurationRepository.GetAsync(cancellationToken);
        return new MailQueueListDto
        {
            Result = await notificationJobRepository.SearchAsync(search, cancellationToken),
            Counts = await notificationJobRepository.CountByStateAsync(search.VisibleServiceIds, cancellationToken),
            IsConfigured = configuration?.IsConfigured == true
        };
    }

    public Task<NotificationJobDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        notificationJobRepository.GetByIdAsync(id, cancellationToken);

    public Task<NotificationJobDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        notificationJobRepository.GetDetailsAsync(id, cancellationToken);

    public async Task<MailActionResultDto> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var job = await notificationJobRepository.GetByIdAsync(id, cancellationToken);
        if (job is null)
        {
            return MailActionResultDto.Of(MailActionResult.NotFound);
        }

        var result = await notificationJobRepository.RetryAsync(id, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (result != NotificationJobChangeResult.Success)
        {
            return MailActionResultDto.Of(ToActionResult(result));
        }

        await auditTrail.RecordAsync(ToAuditRecord(job, AuditActions.MailRetried,
            AuditChanges.Describe(("Tilstand", job.State.GetDisplayName(), NotificationJobState.Scheduled.GetDisplayName()),
                ("Forsøg", job.Attempts.ToString(), "0")), reason: null), cancellationToken);
        return MailActionResultDto.Of(MailActionResult.Success);
    }

    public async Task<MailActionResultDto> CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return MailActionResultDto.Invalid("Reason", "Skriv en begrundelse.");
        }

        var job = await notificationJobRepository.GetByIdAsync(id, cancellationToken);
        if (job is null)
        {
            return MailActionResultDto.Of(MailActionResult.NotFound);
        }

        var result = await notificationJobRepository.CancelAsync(id, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (result != NotificationJobChangeResult.Success)
        {
            return MailActionResultDto.Of(ToActionResult(result));
        }

        await auditTrail.RecordAsync(ToAuditRecord(job, AuditActions.MailCancelled,
            AuditChanges.Describe(("Tilstand", job.State.GetDisplayName(), NotificationJobState.Cancelled.GetDisplayName())), reason.Trim()), cancellationToken);
        return MailActionResultDto.Of(MailActionResult.Success);
    }

    public async Task<TestMailResultDto> SendTestAsync(string recipient, string actor, CancellationToken cancellationToken = default)
    {
        var (valid, _) = EmailListHelper.Parse(recipient);
        if (valid.Count != 1 || valid[0] != recipient.Trim() || valid[0].Length > NotificationJobConfiguration.RecipientLength)
        {
            return new TestMailResultDto { Result = MailActionResult.Invalid, Message = "Skriv én gyldig e-mailadresse." };
        }

        var configuration = await smtpConfigurationRepository.GetAsync(cancellationToken);
        var connection = configuration is { IsConfigured: true } ? await CreateConnectionAsync(configuration, cancellationToken) : null;
        if (configuration is null || connection is null)
        {
            return new TestMailResultDto { Result = MailActionResult.NotConfigured, Message = "SMTP er ikke sat op." };
        }

        var template = await emailTemplateRepository.GetByTypeAsync(EmailTemplateType.TestMail, cancellationToken)
            ?? throw new InvalidOperationException("Skabelonen TestMail findes ikke. Den seedes ved opstart.");
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var rendered = EmailRenderer.Render(template.Subject, template.Body, new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["recipient"] = valid[0],
            ["sentAt"] = displayTimeZone.Format(now, DisplayTimeZone.FullFormat),
            ["appName"] = AppName,
            ["link"] = mailSettings.Link("/Notifications")
        });

        // Testmailen oprettes allerede claimet af denne request, så mailkøen aldrig tager den.
        var owner = $"test:{Guid.NewGuid():N}";
        var (_, job) = await notificationJobRepository.EnqueueAsync(new CreateNotificationJobDto
        {
            Source = NotificationSource.TestMail,
            TemplateType = EmailTemplateType.TestMail,
            TemplateVersion = template.Version,
            Recipient = valid[0],
            Subject = rendered.Subject,
            TextBody = rendered.TextBody,
            HtmlBody = rendered.HtmlBody,
            DueAt = now,
            MaxAttempts = 1,
            LeaseOwner = owner,
            LeaseUntil = now + MailSettings.Lease
        }, cancellationToken);

        var messageId = MessageIdFor(job!, configuration.SenderAddress);
        var sendResult = await SendAsync(connection, job!, rendered.TextBody, rendered.HtmlBody, messageId, cancellationToken);
        var finished = timeProvider.GetUtcNow().UtcDateTime;
        await notificationJobRepository.CompleteAttemptAsync(ToAttempt(job!, owner, now, finished, sendResult, actor,
            sendResult.Outcome == SmtpSendOutcome.Sent ? NotificationJobState.Sent : NotificationJobState.Failed, nextAttemptAt: null, messageId), cancellationToken);

        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.MailTestSent,
            Result = sendResult.Outcome == SmtpSendOutcome.Sent ? AuditResult.Success : AuditResult.Failure,
            TargetType = AuditTargets.Mail,
            TargetId = job!.Id.ToString(),
            TargetName = rendered.Subject,
            Changes = AuditChanges.Values(("Modtager", valid[0]), ("Server", $"{configuration.Host}:{configuration.Port}"),
                ("Udfald", sendResult.Outcome == SmtpSendOutcome.Sent ? "Sendt" : $"Fejlet ({sendResult.ErrorCode})"))
        }, cancellationToken);

        return new TestMailResultDto
        {
            Result = MailActionResult.Success,
            Outcome = sendResult.Outcome,
            Message = sendResult.Message,
            JobId = job.Id
        };
    }

    public async Task<MailProcessResultDto> ProcessDueAsync(string owner, CancellationToken cancellationToken = default)
    {
        var result = new MailProcessResultDto();
        var configuration = await smtpConfigurationRepository.GetAsync(cancellationToken);
        var connection = configuration is { IsConfigured: true } ? await CreateConnectionAsync(configuration, cancellationToken) : null;
        if (configuration is null || connection is null)
        {
            result.NotConfigured = true;
            return result;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var claimed = await notificationJobRepository.ClaimDueAsync(owner, now, now + MailSettings.Lease, mailSettings.BatchSize, cancellationToken);
        result.Claimed = claimed.Count;

        foreach (var item in claimed)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Leasen skal holde, til afsendelsen senest er færdig. Ellers kan en anden instans tage mailen og sende den igen.
            var started = timeProvider.GetUtcNow().UtcDateTime;
            var job = await notificationJobRepository.GetClaimedAsync(item.Job.Id, owner, started + MailSettings.SendTimeout, cancellationToken);
            if (job is null)
            {
                result.Skipped++;
                continue;
            }

            var messageId = MessageIdFor(job, configuration.SenderAddress);
            SmtpSendResultDto sendResult;
            try
            {
                sendResult = await SendAsync(connection, job, item.TextBody, item.HtmlBody, messageId, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unexpected error while sending mail {JobId}", job.Id);
                sendResult = new SmtpSendResultDto
                {
                    Outcome = SmtpSendOutcome.TransientFailure,
                    ErrorCode = "mail.internal_error",
                    Message = "Uventet fejl under afsendelsen. Se loggen."
                };
            }

            var finished = timeProvider.GetUtcNow().UtcDateTime;
            var attempts = job.Attempts + 1;
            var (state, nextAttemptAt) = sendResult.Outcome switch
            {
                SmtpSendOutcome.Sent => (NotificationJobState.Sent, (DateTime?)null),
                SmtpSendOutcome.TransientFailure when attempts < job.MaxAttempts =>
                    (NotificationJobState.Retrying, finished + MailBackoff.Delay(attempts, Random.Shared.NextDouble())),
                _ => (NotificationJobState.DeadLetter, null)
            };

            var saved = await notificationJobRepository.CompleteAttemptAsync(
                ToAttempt(job, owner, started, finished, sendResult, actor: null, state, nextAttemptAt, messageId), cancellationToken);
            if (!saved)
            {
                result.Skipped++;
                continue;
            }

            switch (state)
            {
                case NotificationJobState.Sent:
                    result.Sent++;
                    break;
                case NotificationJobState.Retrying:
                    result.Retrying++;
                    logger.LogWarning("Mail {JobId} failed with {ErrorCode} on attempt {Attempt}, retrying at {NextAttemptAt}",
                        job.Id, sendResult.ErrorCode, attempts, nextAttemptAt);
                    break;
                default:
                    result.DeadLetter++;
                    logger.LogWarning("Mail {JobId} gave up with {ErrorCode} after {Attempts} attempts", job.Id, sendResult.ErrorCode, attempts);
                    break;
            }
        }

        return result;
    }

    private static MailActionResultDto? ValidateSettings(
        string host, int port, SmtpSecurity security, string? userName, string? newPassword, bool hasPassword, string senderAddress, string? senderName)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.Host), "Skriv SMTP-serverens værtsnavn eller IP-adresse.");
        }

        if (host.Length > SmtpConfigurationConfiguration.HostLength || Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.Host), "Værten skal være et gyldigt værtsnavn eller en IP-adresse uden skema og port, fx smtp.example.com.");
        }

        if (port is < 1 or > 65535)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.Port), "Porten skal være mellem 1 og 65535.");
        }

        if (!Enum.IsDefined(security))
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.Security), "Vælg sikkerhed.");
        }

        if (userName is { Length: > SmtpConfigurationConfiguration.AddressLength })
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.UserName), $"Brugernavnet må højst være {SmtpConfigurationConfiguration.AddressLength} tegn.");
        }

        if (userName is not null && security == SmtpSecurity.None)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.Security),
                "Login kræver en krypteret forbindelse (STARTTLS eller SSL/TLS), så adgangskoden ikke sendes i klartekst.");
        }

        if (userName is null && newPassword is not null)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.UserName), "Skriv brugernavnet til adgangskoden, eller lad adgangskoden være tom.");
        }

        if (userName is not null && !hasPassword)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.NewPassword), "Skriv adgangskoden til brugernavnet.");
        }

        if (newPassword is { Length: > MaxPasswordLength })
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.NewPassword), $"Adgangskoden må højst være {MaxPasswordLength} tegn.");
        }

        var (valid, _) = EmailListHelper.Parse(senderAddress);
        if (valid.Count != 1 || valid[0] != senderAddress || senderAddress.Length > SmtpConfigurationConfiguration.AddressLength)
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.SenderAddress), "Skriv én gyldig afsenderadresse, fx keymaster@example.com.");
        }

        if (senderName is { Length: > SmtpConfigurationConfiguration.NameLength })
        {
            return MailActionResultDto.Invalid(nameof(SaveSmtpSettingsDto.SenderName), $"Afsendernavnet må højst være {SmtpConfigurationConfiguration.NameLength} tegn.");
        }

        return null;
    }

    /// <summary>Forbindelsen med adgangskoden fra secret store, hentet lige før afsendelsen. Null, når login mangler sin adgangskode.</summary>
    private async Task<SmtpConnectionDto?> CreateConnectionAsync(SmtpConfigurationDto configuration, CancellationToken cancellationToken)
    {
        string? password = null;
        if (configuration.UserName is not null)
        {
            password = configuration.PasswordSecretId is { } secretId ? await secretRepository.RevealAsync(secretId, cancellationToken) : null;
            if (password is null)
            {
                logger.LogWarning("SMTP has a user name but no password in the secret store. The mail queue is paused until the password is saved again.");
                return null;
            }
        }

        return SmtpConnectionDto.Create(configuration.Host, configuration.Port, configuration.Security, configuration.UserName, password,
            configuration.SenderAddress, configuration.SenderName, MailSettings.SendTimeout);
    }

    /// <summary>Samme Message-ID ved alle forsøg, så modtageren kan genkende en mail, der kommer to gange efter et nedbrud.</summary>
    public static string MessageIdFor(NotificationJobDto job, string senderAddress) =>
        job.MessageId ?? $"{job.Id:N}@{senderAddress[(senderAddress.LastIndexOf('@') + 1)..]}";

    private Task<SmtpSendResultDto> SendAsync(
        SmtpConnectionDto connection, NotificationJobDto job, string textBody, string htmlBody, string messageId, CancellationToken cancellationToken) =>
        smtpService.SendAsync(connection, new OutgoingEmailDto
        {
            To = job.Recipient,
            Subject = job.Subject,
            TextBody = textBody,
            HtmlBody = htmlBody,
            MessageId = messageId
        }, cancellationToken);

    private static CompleteNotificationAttemptDto ToAttempt(
        NotificationJobDto job, string owner, DateTime started, DateTime finished, SmtpSendResultDto sendResult, string? actor,
        NotificationJobState state, DateTime? nextAttemptAt, string messageId) => new()
    {
        JobId = job.Id,
        Owner = owner,
        StartedAt = started,
        DurationMs = (int)Math.Clamp(sendResult.Duration.TotalMilliseconds, 0, int.MaxValue),
        Outcome = sendResult.Outcome switch
        {
            SmtpSendOutcome.Sent => NotificationAttemptOutcome.Sent,
            SmtpSendOutcome.TransientFailure => NotificationAttemptOutcome.TransientFailure,
            _ => NotificationAttemptOutcome.PermanentFailure
        },
        Provider = Provider,
        ErrorCode = sendResult.ErrorCode,
        SmtpStatusCode = sendResult.SmtpStatusCode,
        Message = sendResult.Message,
        Actor = actor,
        NewState = state,
        NextAttemptAt = nextAttemptAt,
        MessageId = messageId,
        SentAt = state == NotificationJobState.Sent ? finished : null,
        Now = finished
    };

    private static MailActionResult ToActionResult(NotificationJobChangeResult result) => result switch
    {
        NotificationJobChangeResult.NotFound => MailActionResult.NotFound,
        NotificationJobChangeResult.InvalidState => MailActionResult.InvalidState,
        _ => MailActionResult.Success
    };

    private static AuditRecord ToAuditRecord(NotificationJobDto job, string action, string? changes, string? reason) => new()
    {
        Action = action,
        TargetType = AuditTargets.Mail,
        TargetId = job.Id.ToString(),
        TargetName = job.Subject,
        ServiceId = job.ServiceId,
        ServiceName = job.ServiceName,
        Environment = job.ServiceEnvironment?.GetDisplayName(),
        Reason = reason,
        Changes = AuditChanges.Values(("Modtager", job.Recipient)) + (changes is null ? string.Empty : "; " + changes)
    };
}
