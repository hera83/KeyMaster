using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace keymaster.Extensions;

public static class EnumExtensions
{
    /// <summary>Navnet fra [Display(Name = ...)], ellers enum-navnet.</summary>
    public static string GetDisplayName(this Enum value) =>
        Display(value)?.GetName() ?? value.ToString();

    /// <summary>Beskrivelsen fra [Display(Description = ...)], ellers en tom tekst.</summary>
    public static string GetDisplayDescription(this Enum value) =>
        Display(value)?.GetDescription() ?? string.Empty;

    private static DisplayAttribute? Display(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>();
}
