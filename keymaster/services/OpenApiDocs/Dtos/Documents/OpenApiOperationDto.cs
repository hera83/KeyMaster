namespace keymaster.Services.OpenApiDocs.Dtos.Documents;

/// <summary>Én operation (metode og sti) i et OpenAPI-dokument.</summary>
public class OpenApiOperationDto
{
    /// <summary>HTTP-metoden med store bogstaver, fx GET.</summary>
    public string Method { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string? OperationId { get; set; }

    public string? Summary { get; set; }

    /// <summary>Beskrivelsen uden linjen "Adgang: …".</summary>
    public string? Description { get; set; }

    /// <summary>Teksten efter "Adgang:" i beskrivelsen (templatens AccessDescriptionTransformer), eller null.</summary>
    public string? Access { get; set; }

    public List<string> Tags { get; set; } = [];

    public bool Deprecated { get; set; }
}
