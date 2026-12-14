namespace keymaster.ViewModels.Search;

/// <summary>Én gruppe i søgeresultatet (Services, API-nøgler, Forbrugere eller Hændelser) med link til hele listen.</summary>
public class SearchGroupViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Icon { get; set; } = string.Empty;

    /// <summary>Det samlede antal fund. Gruppen viser højst DashboardManager.SearchLimit.</summary>
    public int Total { get; set; }

    /// <summary>Siden med hele listen (Vis alle) og dens filtre.</summary>
    public string ListController { get; set; } = string.Empty;

    public Dictionary<string, string> ListRoute { get; set; } = [];

    public List<SearchResultViewModel> Items { get; set; } = [];
}
