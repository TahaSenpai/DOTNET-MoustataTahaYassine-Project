using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Services;

namespace MoustataTahaYassine_MVC.Controllers;

[Authorize(Roles = Roles.Admin)]
public class CategoriesController : BaseController
{
    private readonly ICategorieService _categories;

    public CategoriesController(ICategorieService categories)
    {
        _categories = categories;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _categories.ListerAsync());
    }

    public IActionResult Create()
    {
        return View("Form", new Categorie());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var categorie = await _categories.TrouverAsync(id);
        return categorie == null ? NotFound() : View("Form", categorie);
    }

    // [Bind] : seuls ces champs sont acceptés depuis le formulaire (protection contre l'over-posting).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer([Bind("Id,Nom,Description,Icone")] Categorie categorie)
    {
        if (ModelState.IsValid)
        {
            var resultat = await _categories.EnregistrerAsync(categorie);
            if (resultat.Succes)
            {
                Notifier(resultat);
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, resultat.Message);
        }
        return View("Form", categorie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        Notifier(await _categories.SupprimerAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
