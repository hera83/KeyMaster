using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.AllowedDestinations.Dtos;

namespace keymaster.Repositories.AllowedDestinations.Mappers;

public static class AllowedDestinationMapper
{
    public static readonly Expression<Func<AllowedDestination, AllowedDestinationDto>> ToDtoExpression = x => new AllowedDestinationDto
    {
        Id = x.Id,
        Host = x.Host,
        Port = x.Port,
        Purpose = x.Purpose,
        AllowHttp = x.AllowHttp,
        Description = x.Description,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<AllowedDestination, AllowedDestinationDto> CompiledToDto = ToDtoExpression.Compile();

    public static AllowedDestinationDto ToDto(this AllowedDestination entity) => CompiledToDto(entity);

    public static AllowedDestination ToEntity(this SaveAllowedDestinationDto dto)
    {
        var entity = new AllowedDestination();
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SaveAllowedDestinationDto dto, AllowedDestination entity)
    {
        entity.Host = dto.Host.Trim();
        entity.Port = dto.Port;
        entity.Purpose = dto.Purpose;
        entity.AllowHttp = dto.AllowHttp;
        entity.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
    }
}
