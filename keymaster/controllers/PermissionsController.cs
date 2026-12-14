using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Rettigheder: forklarer, at rettigheder er service-specifikke, og at KeyController-standarden (Standard v1) ikke har
/// rettigheder pr. nøgle. Siden viser derfor N/A, indtil en service med en kontrakt, der understøtter rettigheder, findes.
/// </summary>
public class PermissionsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
