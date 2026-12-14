using keymaster.Extensions;
using keymaster.Managers.Dashboard;
using keymaster.Managers.Dashboard.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Alarms;
using keymaster.ViewModels.ApiKeys;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Search;

public static class SearchViewModelMapper
{
    /// <summary>Teksten uden mellemrum i enderne og højst DashboardManager.SearchMaxLength tegn.</summary>
    public static string NormalizeQuery(string? q)
    {
        var text = (q ?? string.Empty).Trim();
        return text.Length > DashboardManager.SearchMaxLength ? text[..DashboardManager.SearchMaxLength] : text;
    }

    public static bool CanSearch(string text) => text.Length >= DashboardManager.SearchMinLength;

    public static GlobalSearchDto ToGlobalSearchDto(string text, ServiceAccessDto access) => new()
    {
        Text = text,
        Access = access
    };

    public static IndexSearchViewModel ToIndexSearchViewModel(string text, GlobalSearchResultDto? result)
    {
        var model = new IndexSearchViewModel
        {
            Q = text,
            TooShort = text.Length > 0 && !CanSearch(text),
            Searched = result is not null,
            MinLength = DashboardManager.SearchMinLength,
            MaxLength = DashboardManager.SearchMaxLength,
            Total = result?.Total ?? 0
        };
        if (result is null)
        {
            return model;
        }

        List<SearchGroupViewModel> groups =
        [
            new()
            {
                Id = "services",
                Title = "Services",
                Icon = "server",
                Total = result.ServiceTotal,
                ListController = "Services",
                ListRoute = new() { ["q"] = text },
                Items = [.. result.Services.Select(x => new SearchResultViewModel
                {
                    Id = x.Id,
                    Title = x.Name,
                    Detail = Join(x.Environment.GetDisplayName(), x.Group, x.Description),
                    BadgeText = x.Status.GetDisplayName(),
                    BadgeTone = ServicesViewModelMapper.StatusTone(x.Status),
                    Controller = "Services"
                })]
            },
            new()
            {
                Id = "keys",
                Title = "API-nøgler",
                Icon = "key",
                Total = result.KeyTotal,
                ListController = "ApiKeys",
                ListRoute = new() { ["q"] = text },
                Items = [.. result.Keys.Select(x => new SearchResultViewModel
                {
                    Id = x.Id,
                    Title = x.Name,
                    Detail = Join(ApiKeysViewModelMapper.ServiceText(x.ServiceName, x.ServiceEnvironment),
                        x.ConsumerName ?? (x.IsSystemKey ? "Systemnøgle" : null), x.KeyPreview),
                    BadgeText = x.Status.GetDisplayName(),
                    BadgeTone = ApiKeysViewModelMapper.StatusTone(x.Status),
                    Controller = "ApiKeys"
                })]
            },
            new()
            {
                Id = "consumers",
                Title = "Forbrugere",
                Icon = "users",
                Total = result.ConsumerTotal,
                ListController = "Consumers",
                Items = [.. result.Consumers.Select(x => new SearchResultViewModel
                {
                    Id = x.Id,
                    Title = x.Name,
                    Detail = Join(x.OwnerName, x.PrimaryEmail, x.KeyCount == 1 ? "1 nøgle" : $"{x.KeyCount} nøgler"),
                    BadgeText = x.Type.GetDisplayName(),
                    BadgeTone = "blue",
                    Controller = "Consumers"
                })]
            },
            new()
            {
                Id = "incidents",
                Title = "Hændelser",
                Icon = "alert",
                Total = result.IncidentTotal,
                ListController = "Alarms",
                ListRoute = new() { ["q"] = text, ["status"] = AlarmsViewModelMapper.AllFilter },
                Items = [.. result.Incidents.Select(x => new SearchResultViewModel
                {
                    Id = x.Id,
                    Title = x.Title,
                    Detail = Join(AlarmsViewModelMapper.NumberText(x.Number), x.ServiceName ?? "KeyMaster", x.EventType.GetDisplayName()),
                    BadgeText = x.Status.GetDisplayName(),
                    BadgeTone = AlarmsViewModelMapper.StatusTone(x.Status),
                    Controller = "Alarms"
                })]
            }
        ];

        model.Groups = [.. groups.Where(x => x.Total > 0)];
        return model;
    }

    private static string Join(params string?[] parts) =>
        string.Join(" · ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
}
