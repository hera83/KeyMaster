using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// Formålet med et udgående kald. Hvert formål har sin egen HttpClient (OutboundClients), så trafikken er adskilt.
/// En tilladt destination kan gælde ét formål eller alle (null).
/// </summary>
public enum OutboundPurpose
{
    [Display(Name = "KeyController", Description = "Administration af nøgler i services (Master Key).")]
    KeyController,

    [Display(Name = "Overvågning", Description = "Health, REST- og MCP-checks.")]
    Monitor,

    [Display(Name = "Dokumentation", Description = "Hentning af OpenAPI-dokumenter.")]
    Docs,

    [Display(Name = "E-mail (SMTP)", Description = "Afsendelse af mails til SMTP-serveren. Tillad http betyder her ukrypteret SMTP.")]
    Smtp
}
