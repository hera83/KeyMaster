using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.SmtpConfigurations.Dtos;

namespace keymaster.Repositories.SmtpConfigurations.Mappers;

public static class SmtpConfigurationMapper
{
    public static readonly Expression<Func<SmtpConfiguration, SmtpConfigurationDto>> ToDtoExpression = x => new SmtpConfigurationDto
    {
        Id = x.Id,
        Host = x.Host,
        Port = x.Port,
        Security = x.Security,
        UserName = x.UserName,
        PasswordSecretId = x.PasswordSecretId,
        SenderAddress = x.SenderAddress,
        SenderName = x.SenderName,
        ConcurrencyStamp = x.ConcurrencyStamp,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<SmtpConfiguration, SmtpConfigurationDto> CompiledToDto = ToDtoExpression.Compile();

    public static SmtpConfigurationDto ToDto(this SmtpConfiguration entity) => CompiledToDto(entity);

    public static void ApplyTo(this SaveSmtpConfigurationDto dto, SmtpConfiguration entity)
    {
        entity.Host = dto.Host.Trim();
        entity.Port = dto.Port;
        entity.Security = dto.Security;
        entity.UserName = string.IsNullOrWhiteSpace(dto.UserName) ? null : dto.UserName.Trim();
        entity.PasswordSecretId = dto.PasswordSecretId;
        entity.SenderAddress = dto.SenderAddress.Trim();
        entity.SenderName = string.IsNullOrWhiteSpace(dto.SenderName) ? null : dto.SenderName.Trim();
    }
}
