using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Avis des étudiants sur les formations.
[Authorize]
public class EvaluationsController : BaseController
{
    private readonly IEvaluationService _evaluations;

    public EvaluationsController(IEvaluationService evaluations)
    {
        _evaluations = evaluations;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Etudiant)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(EvaluationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Erreur"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        }
        else
        {
            Notifier(await _evaluations.EnregistrerAsync(UserId!, model));
        }
        return Redirect(Url.Action("Details", "Formations", new { id = model.FormationId }) + "#avis");
    }

    // Modération : l'administrateur peut retirer un avis.
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resultat = await _evaluations.SupprimerAsync(id);
        Notifier(resultat);
        return resultat.Id.HasValue
            ? Redirect(Url.Action("Details", "Formations", new { id = resultat.Id }) + "#avis")
            : RedirectToAction("Index", "Home");
    }
}
