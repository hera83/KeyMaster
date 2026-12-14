namespace keymaster.ViewModels.Services;

/// <summary>De adresser, projekttypen giver ud fra base-URL'en. Null betyder, at typen ikke har grænsefladen.</summary>
public sealed record ServiceUrls(string? KeyController, string? Rest, string? Mcp, string? OpenApi);
