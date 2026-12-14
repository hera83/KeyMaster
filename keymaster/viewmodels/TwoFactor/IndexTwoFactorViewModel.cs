namespace keymaster.ViewModels.TwoFactor;

public class IndexTwoFactorViewModel
{
    public bool Enabled { get; set; }
    public DateTime? EnabledAt { get; set; }
    public int RemainingRecoveryCodes { get; set; }

    /// <summary>Kræver brugerens rolle totrinsbekræftelse? Så kan den ikke slås fra.</summary>
    public bool Required { get; set; }
}
