using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Catalogue public (Index, Details) et gestion des formations (Admin).
public class FormationsController : BaseController
{
    private readonly IFormationService _formations;

    public FormationsController(IFormationService formations)
    {
        _formations = formations;
    }

    // GET /Formations?Recherche=...&CategorieId=...&Niveau=...&Tri=...&Page=...
    [AllowAnonymous]
    public async Task<IActionResult> Index(CatalogueViewModel filtre)
    {
        return View(await _formations.CatalogueAsync(filtre));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _formations.DetailsAsync(id, UserId);
        return model == null ? NotFound() : View(model);
    }

    // ---------- Administration ----------

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Gestion(CatalogueViewModel filtre)
    {
        return View(await _formations.CatalogueAsync(filtre, taillePage: 15));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create()
    {
        return View("Form", await _formations.NouveauFormulaireAsync());
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _formations.FormulaireModificationAsync(id);
        return model == null ? NotFound() : View("Form", model);
    }

    // Même action pour la création (Id = 0) et la modification.
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(FormationFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var resultat = await _formations.EnregistrerAsync(model);
            if (resultat.Succes)
            {
                Notifier(resultat);
                return RedirectToAction(nameof(Details), new { id = resultat.Id });
            }
            ModelState.AddModelError(string.Empty, resultat.Message);
        }

        await _formations.RemplirListesAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resultat = await _formations.SupprimerAsync(id);
        Notifier(resultat);
        return resultat.Succes ? RedirectToAction(nameof(Gestion)) : RedirectToAction(nameof(Details), new { id });
    }
}
