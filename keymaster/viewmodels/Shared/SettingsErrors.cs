using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace keymaster.ViewModels.Shared;

/// <summary>Lægger managerens fejl pr. indstilling på det rigtige felt i formularen (Fields[i].Value).</summary>
public static class SettingsErrors
{
    public static void Add(ModelStateDictionary modelState, IReadOnlyList<SettingFieldViewModel> fields, IReadOnlyDictionary<string, string> errors)
    {
        foreach (var (key, error) in errors)
        {
            var index = fields.ToList().FindIndex(x => x.Key == key);
            modelState.AddModelError(index < 0 ? string.Empty : $"Fields[{index}].{nameof(SettingFieldViewModel.Value)}", error);
        }
    }
}
