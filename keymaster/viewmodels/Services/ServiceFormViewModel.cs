using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace keymaster.ViewModels.Services;

/// <summary>Felterne i formularerne Registrér service og Ret service.</summary>
public abstract class ServiceFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Skriv servicens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Servicenavn")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg et miljø.")]
    [EnumDataType(typeof(ServiceEnvironment), ErrorMessage = "Vælg et miljø.")]
    [Display(Name = "Miljø")]
    public ServiceEnvironment? Environment { get; set; }

    [StringLength(500, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    [Display(Name = "Beskrivelse")]
    public string? Description { get; set; }

    [StringLength(100, ErrorMessage = "Gruppen må højst være {1} tegn.")]
    [Display(Name = "Gruppe")]
    public string? Group { get; set; }

    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Ansvarlig")]
    public string? OwnerName { get; set; }

    [StringLength(320, ErrorMessage = "E-mailadressen må højst være {1} tegn.")]
    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mailadresse.")]
    [Display(Name = "Ansvarligs e-mail")]
    public string? OwnerEmail { get; set; }

    [StringLength(50, ErrorMessage = "Versionen må højst være {1} tegn.")]
    [Display(Name = "Version")]
    public string? Version { get; set; }

    [Required(ErrorMessage = "Vælg en projekttype.")]
    [EnumDataType(typeof(ServiceProjectType), ErrorMessage = "Vælg en projekttype.")]
    [Display(Name = "Projekttype")]
    public ServiceProjectType? ProjectType { get; set; }

    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "Base-URL")]
    public string? BaseUrl { get; set; }

    [Required(ErrorMessage = "Skriv KeyController-URL'en, eller udfyld den ud fra projekttypen.")]
    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "KeyController-URL")]
    public string KeyControllerUrl { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "REST-URL (health)")]
    public string? RestUrl { get; set; }

    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "MCP-URL")]
    public string? McpUrl { get; set; }

    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "OpenAPI-dokument")]
    public string? OpenApiUrl { get; set; }

    /// <summary>URL'erne er netop udfyldt ud fra projekttypen (knappen Udfyld uden JavaScript). Kun til visning.</summary>
    [BindNever]
    public bool UrlsFilled { get; set; }

    /// <summary>Stierne for hver projekttype som JSON til knappen Udfyld i site.js. Nøglen er enum-værdien som tal, ligesom option-værdierne fra GetEnumSelectList.</summary>
    public static string UrlTemplatesJson { get; } = JsonSerializer.Serialize(
        Enum.GetValues<ServiceProjectType>()
            .Select(type => (Type: type, Paths: ServiceUrlTemplates.Paths(type)))
            .Where(x => x.Paths is not null)
            .ToDictionary(x => ((int)x.Type).ToString(System.Globalization.CultureInfo.InvariantCulture), x => new
            {
                keyController = x.Paths!.KeyController,
                rest = x.Paths.Rest,
                mcp = x.Paths.Mcp,
                openApi = x.Paths.OpenApi
            }));

    /// <summary>
    /// Adresserne må ikke indeholde nøgler (fx ?api_key=…), for de gemmes og vises i klartekst. Nøgler hører til i secret store.
    /// En IP-adresse, der altid er blokeret (metadata, link-local, multicast), afvises med det samme.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (field, value) in Urls())
        {
            if (string.IsNullOrWhiteSpace(value) || OutboundUrl.Validate(value, out var uri) is not null)
            {
                continue;
            }

            if (SecretRedactor.Redact(value) != value || !string.IsNullOrEmpty(uri!.Fragment))
            {
                yield return new ValidationResult(
                    "Adressen må ikke indeholde en nøgle, et token eller en adgangskode. Nøgler gemmes i felterne til nøgler.", [field]);
            }
            else if ((uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6) &&
                     IPAddress.TryParse(uri.DnsSafeHost, out var address) &&
                     OutboundAddress.Classify(address) is { Class: OutboundAddressClass.Blocked } blocked)
            {
                yield return new ValidationResult(
                    $"Adressen er {blocked.Label}, som KeyMaster aldrig kalder.", [field]);
            }
        }
    }

    private IEnumerable<(string Field, string? Value)> Urls() =>
    [
        (nameof(BaseUrl), BaseUrl),
        (nameof(KeyControllerUrl), KeyControllerUrl),
        (nameof(RestUrl), RestUrl),
        (nameof(McpUrl), McpUrl),
        (nameof(OpenApiUrl), OpenApiUrl)
    ];
}
