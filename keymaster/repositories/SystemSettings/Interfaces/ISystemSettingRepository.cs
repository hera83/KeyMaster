using keymaster.Repositories.SystemSettings.Dtos;

namespace keymaster.Repositories.SystemSettings.Interfaces;

public interface ISystemSettingRepository
{
    /// <summary>Alle gemte indstillinger. Indstillinger uden en række bruger standarden fra appsettings.</summary>
    Task<List<SystemSettingDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Én indstilling, eller null, hvis den ikke er gemt.</summary>
    Task<SystemSettingDto?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer flere indstillinger i én transaktion: en værdi opretter eller retter rækken, og null sletter den, så standarden
    /// gælder igen. Returnerer antallet af ændrede rækker.
    /// </summary>
    Task<int> SaveAsync(IReadOnlyDictionary<string, string?> values, CancellationToken cancellationToken = default);
}
