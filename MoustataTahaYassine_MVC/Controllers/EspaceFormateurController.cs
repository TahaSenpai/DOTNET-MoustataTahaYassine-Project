using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;

namespace MoustataTahaYassine_MVC.Controllers;

// Espace du formateur connecté : SES formations, SES inscrits, SES prochaines sessions.
[Authorize(Roles = Roles.Formateur)]
public class EspaceFormateurController : BaseController
{
    private readonly IFormateurService _formateurs;

    public EspaceFormateurController(IFormateurService formateurs)
    {
        _formateurs = formateurs;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _formateurs.EspaceAsync(UserId!);
        if (model == null)
        {
            TempData["Erreur"] = "Votre compte n'est lié à aucun profil formateur. Contactez l'administration.";
            return RedirectToAction("Index", "Home");
        }
        return View(model);
    }

    // Un formateur ne voit que les inscrits de ses propres formations (sinon 404).
    public async Task<IActionResult> Inscrits(int id)
    {
        var model = await _formateurs.InscritsAsync(id, UserId!);
        return model == null ? NotFound() : View(model);
    }
}
