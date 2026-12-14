using keymaster.Extensions;
using keymaster.Managers.TwoFactor.Dtos;

namespace keymaster.ViewModels.Shared;

/// <summary>Mapning til de dele af totrinsbekræftelsen, som både login (AccountController) og profilen (TwoFactorController) viser.</summary>
public static class TwoFactorSharedViewModelMapper
{
    public static TotpSetupViewModel ToTotpSetupViewModel(this TwoFactorEnrollmentDto enrollment) => new()
    {
        SharedKey = Base32Helper.Group(enrollment.SharedKey),
        QrCodeSvg = QrCodeHelper.ToSvg(enrollment.AuthenticatorUri, "QR-kode, der tilføjer KeyMaster i din authenticator-app")
    };

    public static RecoveryCodesViewModel ToRecoveryCodesViewModel(this List<string> codes, string continueUrl, string continueText) => new()
    {
        Codes = codes,
        ContinueUrl = continueUrl,
        ContinueText = continueText
    };
}
