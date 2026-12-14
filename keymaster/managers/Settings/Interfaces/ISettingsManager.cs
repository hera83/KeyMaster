using keymaster.Managers.Settings.Dtos;
using keymaster.Repositories.Secrets.Dtos;

namespace keymaster.Managers.Settings.Interfaces;

public interface ISettingsManager
{
    /// <summary>Indstillingerne på siden, læst frisk fra databasen.</summary>
    Task<SettingsDto> GetAsync(SettingsPage page, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kontrollerer og gemmer sidens indstillinger. En værdi, der er lig med standarden fra appsettings, gemmes ikke (den følger så
    /// appsettings). Giver Conflict, når <paramref name="stamp"/> ikke passer (ændret af en anden), og Invalid med fejl pr.
    /// indstilling. Gemte ændringer gælder med det samme uden genstart og skrives i revisionsloggen (settings.updated).
    /// </summary>
    Task<SaveSettingsResultDto> SaveAsync(SettingsPage page, IReadOnlyDictionary<string, string?> values, string stamp, Guid? actorId,
        CancellationToken cancellationToken = default);

    /// <summary>Secret store, brugere og totrin, overvågningens hjerteslag og tilladte destinationer til siden Sikkerhed.</summary>
    Task<SecurityStatusDto> GetSecurityStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotation: genkrypterer hemmeligheder med en tidligere nøgle med den aktuelle (højst <see cref="SettingsManager.MaxReencryptPerRun"/>
    /// pr. kald, en afbrudt kørsel kan fortsættes) og skriver resultatet i revisionsloggen (secretstore.reencrypted).
    /// </summary>
    Task<SecretReencryptResultDto> ReencryptSecretsAsync(CancellationToken cancellationToken = default);
}
