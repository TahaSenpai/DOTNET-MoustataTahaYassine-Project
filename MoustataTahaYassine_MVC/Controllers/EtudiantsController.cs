using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Gestion des étudiants par l'administrateur.
// (Les étudiants créent eux-mêmes leur compte via Account/Register.)
[Authorize(Roles = Roles.Admin)]
public class EtudiantsController : BaseController
{
    private readonly IEtudiantService _etudiants;

    public EtudiantsController(IEtudiantService etudiants)
    {
        _etudiants = etudiants;
    }

    public async Task<IActionResult> Index(EtudiantsIndexViewModel filtre)
    {
        return View(await _etudiants.ListerAsync(filtre));
    }

    public async Task<IActionResult> Details(int id)
    {
        var etudiant = await _etudiants.DetailsAsync(id);
        return etudiant == null ? NotFound() : View(etudiant);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _etudiants.FormulaireModificationAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EtudiantFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var resultat = await _etudiants.ModifierAsync(model);
            if (resultat.Succes)
            {
                Notifier(resultat);
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            ModelState.AddModelError(string.Empty, resultat.Message);
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        Notifier(await _etudiants.SupprimerAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
