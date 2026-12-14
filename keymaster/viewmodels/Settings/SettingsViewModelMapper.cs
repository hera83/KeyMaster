using keymaster.Managers.Settings.Dtos;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Settings;

public static class SettingsViewModelMapper
{
    public static IndexSettingsViewModel ToIndexSettingsViewModel(this SettingsDto dto) => new()
    {
        Fields = dto.ToSettingFields(),
        Stamp = dto.Stamp
    };

    /// <summary>Formularen igen med de indsendte værdier og det oprindelige fingeraftryk.</summary>
    public static IndexSettingsViewModel WithDisplay(this IndexSettingsViewModel model, SettingsDto dto) => new()
    {
        Fields = dto.ToSettingFields(model.Fields.ToSettingValues()),
        Stamp = model.Stamp
    };
}
