using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// En kontrols status. Gemmes som tekst. Online og Forringet tæller som oppe i oppetiden. Offline, Afvist, Findes ikke og
/// Protokolfejl tæller som nede. Ukendt, Ikke konfigureret og Pauset er ikke målinger af servicen og tæller ikke med.
/// </summary>
public enum MonitorStatus
{
    [Display(Name = "Online", Description = "Svarer som forventet.")]
    Online,

    [Display(Name = "Forringet", Description = "Svarer, men langsommere end grænsen, eller certifikatet udløber snart.")]
    Degraded,

    [Display(Name = "Offline", Description = "Svarer ikke, svarer med en serverfejl (5xx), eller forbindelsen fejler.")]
    Offline,

    [Display(Name = "Afvist", Description = "Nøglen blev afvist (401 eller 403).")]
    Unauthorized,

    [Display(Name = "Findes ikke", Description = "Adressen findes ikke på servicen (404).")]
    NotFound,

    [Display(Name = "Protokolfejl", Description = "Svaret passer ikke til det forventede: uventet statuskode, omdirigering eller ugyldigt indhold.")]
    ProtocolError,

    [Display(Name = "Ukendt", Description = "Ingen frisk måling: kontrollen har ikke kørt inden for 3 × intervallet, eller den kunne ikke gennemføres.")]
    Unknown,

    [Display(Name = "Ikke konfigureret", Description = "Grænsefladen eller kontrollen er ikke sat op.")]
    NotConfigured,

    [Display(Name = "Pauset", Description = "Overvåges ikke: servicen eller kontrollen er sat på pause.")]
    Paused
}
