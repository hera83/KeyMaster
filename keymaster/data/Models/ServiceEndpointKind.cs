using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>En services grænseflader. KeyController er obligatorisk, REST og MCP er valgfri. Højst én af hver pr. service.</summary>
public enum ServiceEndpointKind
{
    [Display(Name = "KeyController")]
    KeyController,

    [Display(Name = "REST API")]
    Rest,

    [Display(Name = "MCP")]
    Mcp
}
