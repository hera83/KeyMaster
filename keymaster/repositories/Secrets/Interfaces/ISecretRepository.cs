using keymaster.Repositories.Secrets.Dtos;

namespace keymaster.Repositories.Secrets.Interfaces;

public interface ISecretRepository
{
    Task<SecretDto> CreateAsync(CreateSecretDto dto, CancellationToken cancellationToken = default);

    Task<SecretDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Erstatter værdien (ny nonce og den aktuelle nøgle). Id og formål er uændrede. Null, hvis den ikke findes.</summary>
    Task<SecretDto?> ReplaceAsync(Guid id, string value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Dekrypterer værdien. Kun til brug på serveren lige før et kald til et eksternt system.
    /// Værdien må aldrig logges, gemmes, sendes til et view eller lægges i en Dto. Null, hvis den ikke findes.
    /// </summary>
    Task<string?> RevealAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
