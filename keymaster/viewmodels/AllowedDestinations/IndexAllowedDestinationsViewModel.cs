namespace keymaster.ViewModels.AllowedDestinations;

public class IndexAllowedDestinationsViewModel
{
    public List<AllowedDestinationListItemViewModel> Items { get; set; } = [];

    /// <summary>Outbound:RequireAllowlistForPublicAddresses: offentlige adresser kræver også en tilladt destination.</summary>
    public bool RequireAllowlistForPublicAddresses { get; set; }
}
