using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Inscriptions : demande et annulation (Étudiant), validation et refus (Admin).
[Authorize]
public class InscriptionsController : BaseController
{
    private readonly IInscriptionService _inscriptions;

    public InscriptionsController(IInscriptionService inscriptions)
    {
        _inscriptions = inscriptions;
    }

    // ---------- Étudiant ----------

    [Authorize(Roles = Roles.Etudiant)]
    public async Task<IActionResult> MesInscriptions()
    {
        return View(await _inscriptions.MesInscriptionsAsync(UserId!));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Etudiant)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inscrire(int formationId)
    {
        var resultat = await _inscriptions.InscrireAsync(UserId!, formationId);
        Notifier(resultat);
        return RedirectToAction("Details", "Formations", new { id = formationId });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Etudiant)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        Notifier(await _inscriptions.AnnulerAsync(UserId!, id));
        return RedirectToAction(nameof(MesInscriptions));
    }

    // ---------- Administration ----------

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Index(InscriptionsAdminViewModel filtre)
    {
        return View(await _inscriptions.ListerAsync(filtre));
    }

    // Valider, refuser ou remettre en attente. Revient à la liste avec les mêmes filtres.
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatut(int id, StatutInscription statut, string? retour)
    {
        Notifier(await _inscriptions.ChangerStatutAsync(id, statut));
        return !string.IsNullOrEmpty(retour) && Url.IsLocalUrl(retour)
            ? Redirect(retour)
            : RedirectToAction(nameof(Index));
    }
}
