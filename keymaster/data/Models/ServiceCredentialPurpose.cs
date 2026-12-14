using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad en services nøgle bruges til. Værdien ligger altid i secret store.</summary>
public enum ServiceCredentialPurpose
{
    [Display(Name = "Master Key", Description = "Administration af nøgler via KeyController.")]
    Master,

    [Display(Name = "Overvågningsnøgle", Description = "Valgfri nøgle med læseadgang til REST- og MCP-checks.")]
    Monitor
}
