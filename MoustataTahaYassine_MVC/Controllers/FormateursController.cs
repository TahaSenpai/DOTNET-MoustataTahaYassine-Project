using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Gestion des formateurs par l'administrateur (création du compte + du profil).
[Authorize(Roles = Roles.Admin)]
public class FormateursController : BaseController
{
    private readonly IFormateurService _formateurs;

    public FormateursController(IFormateurService formateurs)
    {
        _formateurs = formateurs;
    }

    public async Task<IActionResult> Index(string? recherche)
    {
        ViewData["Recherche"] = recherche;
        return View(await _formateurs.ListerAsync(recherche));
    }

    public async Task<IActionResult> Details(int id)
    {
        var formateur = await _formateurs.DetailsAsync(id);
        return formateur == null ? NotFound() : View(formateur);
    }

    public IActionResult Create()
    {
        return View("Form", new FormateurFormViewModel());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _formateurs.FormulaireModificationAsync(id);
        return model == null ? NotFound() : View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(FormateurFormViewModel model)
    {
        // Le mot de passe n'est demandé qu'à la création du compte
        if (model.EstCreation && string.IsNullOrWhiteSpace(model.MotDePasse))
        {
            ModelState.AddModelError(nameof(model.MotDePasse), "Le mot de passe est obligatoire pour créer le compte");
        }

        if (ModelState.IsValid)
        {
            var resultat = model.EstCreation
                ? await _formateurs.CreerAsync(model)
                : await _formateurs.ModifierAsync(model);

            if (resultat.Succes)
            {
                Notifier(resultat);
                return RedirectToAction(nameof(Details), new { id = resultat.Id });
            }
            ModelState.AddModelError(string.Empty, resultat.Message);
        }
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resultat = await _formateurs.SupprimerAsync(id);
        Notifier(resultat);
        return resultat.Succes ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }
}
