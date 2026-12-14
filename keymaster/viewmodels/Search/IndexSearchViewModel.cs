namespace keymaster.ViewModels.Search;

/// <summary>Den globale søgning: teksten og resultaterne pr. gruppe, kun inden for brugerens adgang.</summary>
public class IndexSearchViewModel
{
    public string Q { get; set; } = string.Empty;

    /// <summary>Der er skrevet noget, men det er for kort til at søge på.</summary>
    public bool TooShort { get; set; }

    /// <summary>Der er søgt (teksten er lang nok).</summary>
    public bool Searched { get; set; }

    public int MinLength { get; set; }

    public int MaxLength { get; set; }

    public int Total { get; set; }

    /// <summary>Kun grupper med resultater.</summary>
    public List<SearchGroupViewModel> Groups { get; set; } = [];
}
