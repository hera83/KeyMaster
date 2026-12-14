using keymaster.Services.KeyController.Dtos.Keys;

namespace keymaster.Services.KeyController.Interfaces;

/// <summary>
/// En services KeyController (templatens KeysController). Alle kald sender Master Key i x-api-key gennem den udgående
/// klient OutboundClients.KeyController. Fjerne fejl returneres som et klassificeret resultat og kastes ikke.
/// </summary>
public interface IKeyControllerService
{
    /// <summary>Tester forbindelsen og Master Key med GetAll (kun læsning). Værdien er antallet af nøgler.</summary>
    Task<KeyControllerResult<int>> ValidateAsync(KeyControllerConnection connection, CancellationToken cancellationToken = default);

    /// <summary>
    /// Henter hele listen med GetAll. Lykkes kun, når svaret er 200 og kan læses helt, og id'erne er gyldige og unikke.
    /// Alt andet er et ufuldstændigt svar, som aldrig må slette noget lokalt.
    /// </summary>
    Task<KeyControllerResult<List<KeyDto>>> GetSnapshotAsync(KeyControllerConnection connection, CancellationToken cancellationToken = default);

    Task<KeyControllerResult<KeyDto>> GetKeyAsync(KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter en nøgle. Timeout giver UnknownOutcome: nøglen kan være oprettet, og kaldet gentages aldrig automatisk.</summary>
    Task<KeyControllerResult<IssuedKeyResponseDto>> CreateKeyAsync(
        KeyControllerConnection connection, CreateKeyRequestDto request, CancellationToken cancellationToken = default);

    Task<KeyControllerResult<KeyDto>> UpdateKeyAsync(
        KeyControllerConnection connection, Guid id, UpdateKeyRequestDto request, CancellationToken cancellationToken = default);

    Task<KeyControllerResult> DeleteKeyAsync(KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Giver nøglen en ny værdi. Timeout giver UnknownOutcome: den gamle værdi kan være ugyldig.</summary>
    Task<KeyControllerResult<IssuedKeyResponseDto>> RolloverKeyAsync(
        KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default);
}
