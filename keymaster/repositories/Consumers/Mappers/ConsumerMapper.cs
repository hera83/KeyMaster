using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.Consumers.Dtos;

namespace keymaster.Repositories.Consumers.Mappers;

public static class ConsumerMapper
{
    public static readonly Expression<Func<Consumer, ConsumerDto>> ToDtoExpression = x => new ConsumerDto
    {
        Id = x.Id,
        Name = x.Name,
        Type = x.Type,
        OwnerName = x.OwnerName,
        PrimaryEmail = x.PrimaryEmail,
        SecondaryEmail = x.SecondaryEmail,
        Purpose = x.Purpose,
        Notes = x.Notes,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Consumer, ConsumerDto> CompiledToDto = ToDtoExpression.Compile();

    public static ConsumerDto ToDto(this Consumer entity) => CompiledToDto(entity);

    public static Consumer ToEntity(this SaveConsumerDto dto)
    {
        var entity = new Consumer();
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SaveConsumerDto dto, Consumer entity)
    {
        entity.Name = dto.Name.Trim();
        entity.Type = dto.Type;
        entity.OwnerName = Clean(dto.OwnerName);
        entity.PrimaryEmail = Clean(dto.PrimaryEmail);
        entity.SecondaryEmail = Clean(dto.SecondaryEmail);
        entity.Purpose = Clean(dto.Purpose);
        entity.Notes = Clean(dto.Notes);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
