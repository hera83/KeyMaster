namespace keymaster.ViewModels.Shared;

public class NavigationSectionViewModel
{
    public string Title { get; set; } = string.Empty;
    public List<NavigationItemViewModel> Items { get; set; } = [];
}
