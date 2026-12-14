namespace keymaster.Infrastructure.Outbound;

/// <summary>Sektionen Outbound i konfigurationen.</summary>
public sealed class OutboundPolicySettings
{
    public const string Section = "Outbound";

    /// <summary>Kræv en tilladt destination også for offentlige adresser (fx på en arbejdsinstans). Standard: false.</summary>
    public bool RequireAllowlistForPublicAddresses { get; set; }

    public static OutboundPolicySettings From(IConfiguration configuration) =>
        configuration.GetSection(Section).Get<OutboundPolicySettings>() ?? new OutboundPolicySettings();
}
