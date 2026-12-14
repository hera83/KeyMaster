using keymaster.Managers.Health.Interfaces;
using keymaster.ViewModels.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>Til drift og ekstern overvågning. Svarer kort JSON uden interne detaljer og kræver ikke login (bevidst afvigelse, se projektfilen).</summary>
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class HealthController(IHealthManager healthManager, TimeProvider timeProvider) : Controller
{
    /// <summary>Processen kører og svarer.</summary>
    [HttpGet]
    public IActionResult Live() =>
        Json(HealthViewModelMapper.ToLiveHealthViewModel(timeProvider.GetUtcNow().UtcDateTime));

    /// <summary>Appen er klar: databasen kan nås og er migreret, og overvågningen kører, når baggrundsjob er slået til. Ellers 503.</summary>
    [HttpGet]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var readiness = await healthManager.GetReadinessAsync(cancellationToken);
        var model = HealthViewModelMapper.ToReadyHealthViewModel(readiness.IsReady, timeProvider.GetUtcNow().UtcDateTime);
        return readiness.IsReady ? Json(model) : StatusCode(StatusCodes.Status503ServiceUnavailable, model);
    }

    /// <summary>Overvågningens baggrundsjob kører (hjerteslag inden for 90 sekunder fra en vilkårlig instans). Ellers 503.</summary>
    [HttpGet]
    public async Task<IActionResult> Worker(CancellationToken cancellationToken)
    {
        var running = await healthManager.IsMonitorAliveAsync(cancellationToken);
        var model = HealthViewModelMapper.ToWorkerHealthViewModel(running, timeProvider.GetUtcNow().UtcDateTime);
        return running ? Json(model) : StatusCode(StatusCodes.Status503ServiceUnavailable, model);
    }
}
