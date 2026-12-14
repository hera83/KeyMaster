namespace keymaster.ViewModels.Documentation;

public class OpenApiOperationViewModel
{
    public string Method { get; set; } = string.Empty;
    public string MethodTone { get; set; } = "gray";
    public string Path { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? Description { get; set; }
    public string? Access { get; set; }
    public string? OperationId { get; set; }
    public string? TagsText { get; set; }
    public bool Deprecated { get; set; }
}
