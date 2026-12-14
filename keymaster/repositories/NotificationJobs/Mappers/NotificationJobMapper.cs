using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.NotificationJobs.Dtos;

namespace keymaster.Repositories.NotificationJobs.Mappers;

public static class NotificationJobMapper
{
    public static readonly Expression<Func<NotificationJob, NotificationJobDto>> ToDtoExpression = x => new NotificationJobDto
    {
        Id = x.Id,
        Source = x.Source,
        TemplateType = x.TemplateType,
        TemplateVersion = x.TemplateVersion,
        Recipient = x.Recipient,
        Subject = x.Subject,
        ServiceId = x.ServiceId,
        ServiceName = x.Service == null ? null : x.Service.Name,
        ServiceEnvironment = x.Service == null ? null : x.Service.Environment,
        RelatedId = x.RelatedId,
        ExpiryRevision = x.ExpiryRevision,
        DedupKey = x.DedupKey,
        State = x.State,
        DueAt = x.DueAt,
        NextAttemptAt = x.NextAttemptAt,
        Attempts = x.Attempts,
        MaxAttempts = x.MaxAttempts,
        LeaseOwner = x.LeaseOwner,
        LeaseUntil = x.LeaseUntil,
        ErrorCode = x.ErrorCode,
        LastError = x.LastError,
        MessageId = x.MessageId,
        SentAt = x.SentAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<NotificationAttempt, NotificationAttemptDto>> ToAttemptDtoExpression = x => new NotificationAttemptDto
    {
        Id = x.Id,
        Number = x.Number,
        StartedAt = x.StartedAt,
        DurationMs = x.DurationMs,
        Outcome = x.Outcome,
        Provider = x.Provider,
        ErrorCode = x.ErrorCode,
        SmtpStatusCode = x.SmtpStatusCode,
        Message = x.Message,
        Actor = x.Actor
    };

    public static NotificationJob ToEntity(this CreateNotificationJobDto dto) => new()
    {
        Source = dto.Source,
        TemplateType = dto.TemplateType,
        TemplateVersion = dto.TemplateVersion,
        Recipient = dto.Recipient.Trim(),
        Subject = dto.Subject.Truncate(NotificationJobConfiguration.SubjectLength),
        TextBody = dto.TextBody.Truncate(NotificationJobConfiguration.BodyLength),
        HtmlBody = dto.HtmlBody.Truncate(NotificationJobConfiguration.BodyLength),
        ServiceId = dto.ServiceId,
        RelatedId = dto.RelatedId,
        ExpiryRevision = dto.ExpiryRevision,
        DedupKey = dto.DedupKey,
        DueAt = dto.DueAt,
        NextAttemptAt = dto.LeaseOwner is null ? dto.DueAt : null,
        MaxAttempts = dto.MaxAttempts,
        State = dto.LeaseOwner is null ? NotificationJobState.Scheduled : NotificationJobState.Sending,
        LeaseOwner = dto.LeaseOwner,
        LeaseUntil = dto.LeaseUntil
    };

    public static NotificationAttempt ToAttempt(this CompleteNotificationAttemptDto dto, int number) => new()
    {
        JobId = dto.JobId,
        Number = number,
        StartedAt = dto.StartedAt,
        DurationMs = dto.DurationMs,
        Outcome = dto.Outcome,
        Provider = dto.Provider,
        ErrorCode = dto.ErrorCode,
        SmtpStatusCode = dto.SmtpStatusCode,
        Message = dto.Message is null ? null : SecretRedactor.Redact(dto.Message).Truncate(NotificationAttemptConfiguration.MessageLength),
        Actor = dto.Actor
    };
}
