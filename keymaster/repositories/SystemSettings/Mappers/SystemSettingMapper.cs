using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.SystemSettings.Dtos;

namespace keymaster.Repositories.SystemSettings.Mappers;

public static class SystemSettingMapper
{
    public static readonly Expression<Func<SystemSetting, SystemSettingDto>> ToDtoExpression = x => new SystemSettingDto
    {
        Key = x.Key,
        Value = x.Value,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<SystemSetting, SystemSettingDto> CompiledToDto = ToDtoExpression.Compile();

    public static SystemSettingDto ToDto(this SystemSetting entity) => CompiledToDto(entity);

    public static SystemSetting ToEntity(string key, string value) => new() { Key = key, Value = value };
}
