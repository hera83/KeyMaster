using keymaster.Repositories.Health.Interfaces;
using keymaster.ViewModels.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>Til drift og ekstern overvågning. Svarer kort JSON uden interne detaljer og kræver ikke login (bevidst afvigelse, se projektfilen).</summary>
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class HealthController(IHealthRepository healthRepository, TimeProvider timeProvider) : Controller
{
    /// <summary>Processen kører og svarer.</summary>
    [HttpGet]
    public IActionResult Live() =>
        Json(HealthViewModelMapper.ToLiveHealthViewModel(timeProvider.GetUtcNow().UtcDateTime));

    /// <summary>Appen er klar: databasen kan nås og er migreret. Ellers 503.</summary>
    [HttpGet]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var ready = await healthRepository.IsDatabaseReadyAsync(cancellationToken);
        var model = HealthViewModelMapper.ToReadyHealthViewModel(ready, timeProvider.GetUtcNow().UtcDateTime);
        return ready ? Json(model) : StatusCode(StatusCodes.Status503ServiceUnavailable, model);
    }
}
