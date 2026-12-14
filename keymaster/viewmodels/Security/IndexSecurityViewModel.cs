using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Security;

/// <summary>Administration → Sikkerhed: sikkerhedsindstillingerne og systemets tilstand.</summary>
public class IndexSecurityViewModel
{
    public List<SettingFieldViewModel> Fields { get; set; } = [];

    public string Stamp { get; set; } = string.Empty;

    public SecurityStatusViewModel Status { get; set; } = new();
}
