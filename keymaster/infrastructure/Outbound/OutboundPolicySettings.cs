using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Indstillingen for offentlige adresser. Den kommer fra systemindstillingerne (Administration → Sikkerhed, standard fra
/// Outbound:RequireAllowlistForPublicAddresses) og læses ved hvert kald.
/// </summary>
public sealed class OutboundPolicySettings(SystemSettingsProvider settings)
{
    /// <summary>Kræv en tilladt destination også for offentlige adresser (fx på en arbejdsinstans). Standard: false.</summary>
    public bool RequireAllowlistForPublicAddresses => settings.Current.RequireAllowlistForPublicAddresses;
}
