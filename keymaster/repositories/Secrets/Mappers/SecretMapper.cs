using System.Linq.Expressions;
using System.Text.RegularExpressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.Secrets.Dtos;

namespace keymaster.Repositories.Secrets.Mappers;

public static partial class SecretMapper
{
    public static readonly Expression<Func<Secret, SecretDto>> ToDtoExpression = x => new SecretDto
    {
        Id = x.Id,
        Purpose = x.Purpose,
        KeyId = x.KeyId,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Secret, SecretDto> CompiledToDto = ToDtoExpression.Compile();

    public static SecretDto ToDto(this Secret entity) => CompiledToDto(entity);

    /// <summary>Rækken uden værdi. Repositoriet krypterer værdien bagefter, fordi associated data bruger rækkens Id.</summary>
    public static Secret ToEntity(this CreateSecretDto dto)
    {
        var purpose = dto.Purpose.Trim();
        if (purpose.Length > SecretConfiguration.PurposeLength || !PurposePattern().IsMatch(purpose))
        {
            throw new ArgumentException("Formålet skal være små bogstaver, tal, punktum og bindestreg, fx \"service.master-key\".", nameof(dto));
        }

        return new Secret { Purpose = purpose };
    }

    /// <summary>Associated data til AES-GCM: binder ciphertexten til rækkens Id og formål.</summary>
    public static string AssociatedData(Guid id, string purpose) => $"keymaster:secret:{id:N}:{purpose}";

    [GeneratedRegex("^[a-z0-9]+(?:[.-][a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex PurposePattern();
}
