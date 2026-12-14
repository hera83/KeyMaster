namespace keymaster.ViewModels.Documentation;

public class IndexDocumentationViewModel
{
    /// <summary>Brugeren har adgang til mindst én service eller ét miljø.</summary>
    public bool HasAnyAccess { get; set; }

    public List<DocumentationServiceViewModel> Services { get; set; } = [];
}
