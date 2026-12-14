using System.ComponentModel.DataAnnotations;

namespace keymaster.Services.KeyController;

/// <summary>Det, en KeyController-kontrakt kan understøtte.</summary>
public enum KeyControllerCapability
{
    [Display(Name = "Liste over nøgler")]
    ListKeys,

    [Display(Name = "Hent én nøgle")]
    GetKey,

    [Display(Name = "Opret nøgle")]
    CreateKey,

    [Display(Name = "Ret nøgle")]
    UpdateKey,

    [Display(Name = "Slet nøgle")]
    DeleteKey,

    [Display(Name = "Rollover af nøgle")]
    RolloverKey,

    [Display(Name = "Rettigheder pr. nøgle")]
    Permissions,

    [Display(Name = "Rotation af Master Key")]
    MasterKeyRotation,

    [Display(Name = "Brugsstatistik")]
    UsageStatistics
}
