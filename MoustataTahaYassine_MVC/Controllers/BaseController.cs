using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Services;

namespace MoustataTahaYassine_MVC.Controllers;

// Outils communs à tous les contrôleurs.
public abstract class BaseController : Controller
{
    // Id du compte connecté (null pour un visiteur).
    protected string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // Message affiché en haut de la page suivante (vert = succès, rouge = erreur).
    protected void Notifier(ResultatOperation resultat)
    {
        TempData[resultat.Succes ? "Message" : "Erreur"] = resultat.Message;
    }
}
