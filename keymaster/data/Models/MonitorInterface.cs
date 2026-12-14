using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Et berørt endpoint i en hændelse: en af servicens grænseflader eller KeyMasters egne job. Gemmes som tekst.</summary>
public enum MonitorInterface
{
    [Display(Name = "KeyController")]
    KeyController,

    [Display(Name = "REST")]
    Rest,

    [Display(Name = "MCP")]
    Mcp,

    [Display(Name = "TLS")]
    Tls,

    [Display(Name = "Synkronisering")]
    KeySync,

    [Display(Name = "Overvågning")]
    Worker
}
