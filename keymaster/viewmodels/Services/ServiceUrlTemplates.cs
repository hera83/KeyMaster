using keymaster.Data.Models;

namespace keymaster.ViewModels.Services;

/// <summary>
/// Standardruterne for templatens projekttyper. Udfylder URL'erne ud fra base-URL'en, når brugeren beder om det.
/// Ruterne gættes aldrig: projekttypen Andet giver ingen forslag, og brugeren kan altid rette adresserne.
/// </summary>
public static class ServiceUrlTemplates
{
    /// <summary>Stierne efter base-URL'en for en projekttype, eller null for Andet.</summary>
    public static ServiceUrls? Paths(ServiceProjectType projectType) => projectType switch
    {
        ServiceProjectType.Api => new ServiceUrls("/Keys", "/Health/Get", null, "/openapi/v1.json"),
        ServiceProjectType.Combined => new ServiceUrls("/api/Keys", "/api/Health/Get", null, "/api/openapi/v1.json"),
        ServiceProjectType.ApiMcp => new ServiceUrls("/api/Keys", "/api/Health/Get", "/mcp", "/api/openapi/v1.json"),
        _ => null
    };

    /// <summary>Adresserne for projekttypen med base-URL'en foran (uden afsluttende /), eller null for Andet eller uden base-URL.</summary>
    public static ServiceUrls? Derive(ServiceProjectType projectType, string? baseUrl)
    {
        var paths = Paths(projectType);
        if (paths is null || string.IsNullOrWhiteSpace(baseUrl))
        {
            return null;
        }

        var root = baseUrl.Trim().TrimEnd('/');
        return new ServiceUrls(
            Combine(root, paths.KeyController),
            Combine(root, paths.Rest),
            Combine(root, paths.Mcp),
            Combine(root, paths.OpenApi));
    }

    private static string? Combine(string root, string? path) => path is null ? null : root + path;
}
