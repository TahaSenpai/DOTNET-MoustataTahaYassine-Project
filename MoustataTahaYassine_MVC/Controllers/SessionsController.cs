using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Planning des sessions d'une formation (Admin). Les sessions s'affichent sur la page de la formation.
[Authorize(Roles = Roles.Admin)]
public class SessionsController : BaseController
{
    private readonly ISessionService _sessions;

    public SessionsController(ISessionService sessions)
    {
        _sessions = sessions;
    }

    // GET /Sessions/Create?formationId=3
    public async Task<IActionResult> Create(int formationId)
    {
        var model = await _sessions.NouveauFormulaireAsync(formationId);
        return model == null ? NotFound() : View("Form", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _sessions.FormulaireModificationAsync(id);
        return model == null ? NotFound() : View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(SessionFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var resultat = await _sessions.EnregistrerAsync(model);
            if (resultat.Succes)
            {
                Notifier(resultat);
                return RedirectToAction("Details", "Formations", new { id = resultat.Id });
            }
            ModelState.AddModelError(string.Empty, resultat.Message);
        }
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resultat = await _sessions.SupprimerAsync(id);
        Notifier(resultat);
        return resultat.Id.HasValue
            ? RedirectToAction("Details", "Formations", new { id = resultat.Id })
            : RedirectToAction("Gestion", "Formations");
    }
}
