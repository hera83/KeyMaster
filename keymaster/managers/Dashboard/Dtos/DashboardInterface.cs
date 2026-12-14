using System.ComponentModel.DataAnnotations;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>De tre grænseflader, graferne viser hver for sig.</summary>
public enum DashboardInterface
{
    [Display(Name = "KeyController")]
    KeyController,

    /// <summary>REST health og REST-testen lagt sammen.</summary>
    [Display(Name = "REST")]
    Rest,

    /// <summary>MCP-protokollen (forbindelse og forhandling).</summary>
    [Display(Name = "MCP")]
    Mcp
}
