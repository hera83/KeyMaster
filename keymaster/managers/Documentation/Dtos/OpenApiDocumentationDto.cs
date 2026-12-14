using keymaster.Repositories.ApiDocuments.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.OpenApiDocs.Dtos.Documents;

namespace keymaster.Managers.Documentation.Dtos;

/// <summary>Servicens OpenAPI-kontrakt: det gemte dokument (redigeret) og det læst som tekst.</summary>
public class OpenApiDocumentationDto
{
    public ServiceDto Service { get; set; } = new();

    /// <summary>Det gemte dokument med indhold, eller null, hvis det aldrig er forsøgt hentet.</summary>
    public ApiDocumentDto? Document { get; set; }

    /// <summary>Dokumentet læst som tekst, eller null, hvis der ikke er noget indhold, eller det ikke kan læses.</summary>
    public OpenApiDocumentDto? Parsed { get; set; }

    /// <summary>Fejlen, hvis det gemte indhold ikke kan læses.</summary>
    public string? ParseError { get; set; }
}
