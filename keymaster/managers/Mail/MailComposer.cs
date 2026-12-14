using System.Security.Cryptography;
using System.Text;
using keymaster.Data.Configurations;
using keymaster.Extensions;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Mail.Dtos;
using keymaster.Repositories.EmailTemplates.Interfaces;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.NotificationJobs.Interfaces;

namespace keymaster.Managers.Mail;

/// <summary>
/// Lægger mails i kø: renderer den aktuelle skabelon og laver én mail pr. gyldig modtager med dedup pr. modtager. Statisk, så
/// både MailManager og NotificationManager bruger præcis samme vej (managers kalder ikke hinanden). Kalderen giver sine
/// repositories med.
/// </summary>
public static class MailComposer
{
    public const string AppName = "KeyMaster";
    public const int MaxDedupKeyLength = 160;

    /// <summary>Mails til samme modtager med samme DedupKey sendes kun én gang. Modtageren indgår som hash, så nøglen har fast længde.</summary>
    public static string RecipientDedupKey(string dedupKey, string recipient) =>
        $"{dedupKey}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipient.Trim().ToLowerInvariant())))[..16]}";

    public static async Task<EnqueueMailResultDto> EnqueueAsync(
        EnqueueMailDto dto,
        IEmailTemplateRepository emailTemplateRepository,
        INotificationJobRepository notificationJobRepository,
        MailSettings mailSettings,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        if (dto.DedupKey is { Length: > MaxDedupKeyLength })
        {
            throw new ArgumentException($"DedupKey må højst være {MaxDedupKeyLength} tegn.", nameof(dto));
        }

        var (valid, invalid) = EmailListHelper.Parse(string.Join("\n", dto.Recipients));
        var result = new EnqueueMailResultDto { Invalid = invalid };
        result.Invalid.AddRange(valid.Where(x => x.Length > NotificationJobConfiguration.RecipientLength));
        var recipients = valid.Where(x => x.Length <= NotificationJobConfiguration.RecipientLength).ToList();

        // Modtagere, der allerede har mailen, springes over, før skabelonen renderes. Det unikke indeks fanger resten.
        if (dto.DedupKey is { } dedupKey && recipients.Count > 0)
        {
            var existing = await notificationJobRepository.GetExistingDedupKeysAsync(
                recipients.Select(x => RecipientDedupKey(dedupKey, x)).ToList(), cancellationToken);
            result.Duplicates += recipients.RemoveAll(x => existing.Contains(RecipientDedupKey(dedupKey, x)));
        }

        if (recipients.Count == 0)
        {
            return result;
        }

        var template = await emailTemplateRepository.GetByTypeAsync(dto.Type, cancellationToken)
            ?? throw new InvalidOperationException($"Skabelonen {dto.Type} findes ikke. Den seedes ved opstart.");

        var values = new Dictionary<string, string?>(dto.Values, StringComparer.Ordinal)
        {
            ["appName"] = AppName,
            ["link"] = dto.LinkPath is null ? null : mailSettings.Link(dto.LinkPath)
        };
        var rendered = EmailRenderer.Render(template.Subject, template.Body, values);

        foreach (var recipient in recipients)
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

        return result;
    }
}
