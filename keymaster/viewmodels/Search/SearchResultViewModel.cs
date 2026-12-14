namespace keymaster.ViewModels.Search;

/// <summary>Ét fund med link til dets side.</summary>
public class SearchResultViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Detail { get; set; }

    public string? BadgeText { get; set; }

    public string BadgeTone { get; set; } = "gray";

    public string Controller { get; set; } = string.Empty;
}
