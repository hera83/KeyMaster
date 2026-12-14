namespace keymaster.Managers.TwoFactor.Dtos;

public class TwoFactorStatusDto
{
    public bool Enabled { get; set; }
    public DateTime? EnabledAt { get; set; }
    public int RemainingRecoveryCodes { get; set; }
}
