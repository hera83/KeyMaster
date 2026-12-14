using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Infrastructure.Navigation;

/// <summary>Sidebarens menu ud fra NavigationMenu. Viser kun punkter, brugerens policies giver adgang til. Adgangen håndhæves stadig af controllerne.</summary>
public class NavigationViewComponent(IAuthorizationService authorizationService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var currentController = RouteData.Values["controller"]?.ToString();
        var model = new NavigationViewModel();

        foreach (var section in NavigationMenu.Sections)
        {
            var items = new List<NavigationItemViewModel>();
            foreach (var item in section.Items)
            {
                if (item.Policy is not null && !(await authorizationService.AuthorizeAsync(UserClaimsPrincipal, item.Policy)).Succeeded)
                {
                    continue;
                }

                items.Add(new NavigationItemViewModel
                {
                    Title = item.Title,
                    Controller = item.Controller,
                    Action = item.Action,
                    Icon = item.Icon,
                    IsActive = item.Controllers.Contains(currentController, StringComparer.OrdinalIgnoreCase)
                });
            }

            if (items.Count > 0)
            {
                model.Sections.Add(new NavigationSectionViewModel { Title = section.Title, Items = items });
            }
        }

        return View(model);
    }
}
