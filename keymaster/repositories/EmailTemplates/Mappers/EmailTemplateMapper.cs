using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.EmailTemplates.Dtos;

namespace keymaster.Repositories.EmailTemplates.Mappers;

public static class EmailTemplateMapper
{
    public static readonly Expression<Func<EmailTemplate, EmailTemplateDto>> ToDtoExpression = x => new EmailTemplateDto
    {
        Id = x.Id,
        Type = x.Type,
        Subject = x.Subject,
        Body = x.Body,
        Version = x.Version,
        ConcurrencyStamp = x.ConcurrencyStamp,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<EmailTemplate, EmailTemplateDto> CompiledToDto = ToDtoExpression.Compile();

    public static EmailTemplateDto ToDto(this EmailTemplate entity) => CompiledToDto(entity);

    public static void ApplyTo(this UpdateEmailTemplateDto dto, EmailTemplate entity)
    {
        entity.Subject = dto.Subject.Trim();
        entity.Body = dto.Body.ReplaceLineEndings("\n").Trim();
    }
}
