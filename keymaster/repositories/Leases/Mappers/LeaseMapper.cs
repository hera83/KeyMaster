using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.Leases.Dtos;

namespace keymaster.Repositories.Leases.Mappers;

public static class LeaseMapper
{
    public static readonly Expression<Func<Lease, LeaseDto>> ToDtoExpression = x => new LeaseDto
    {
        Name = x.Name,
        Owner = x.Owner,
        ExpiresAt = x.ExpiresAt
    };

    public static Lease ToEntity(string name, string owner, DateTime expiresAt) => new() { Name = name, Owner = owner, ExpiresAt = expiresAt };
}
