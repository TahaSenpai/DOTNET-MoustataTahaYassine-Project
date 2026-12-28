using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Gère la connexion, l'inscription et la déconnexion avec un cookie.
public class AccountController : BaseController
{
    private readonly ICompteService _comptes;
    private readonly IEtudiantService _etudiants;

    // Les services sont fournis automatiquement par l'injection de dépendances (Program.cs)
    public AccountController(ICompteService comptes, IEtudiantService etudiants)
    {
        _comptes = comptes;
        _etudiants = etudiants;
    }

    // ---------- INSCRIPTION ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // 1. Vérifie les Data Annotations du ViewModel
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 2. Crée le compte, lui donne le rôle Etudiant et crée le profil (une seule transaction)
        var (user, erreurs) = await _etudiants.CreerCompteAsync(model);
        if (user == null)
        {
            // Affiche les erreurs (email déjà utilisé, mot de passe trop faible...)
            foreach (var erreur in erreurs)
            {
                ModelState.AddModelError(string.Empty, erreur);
            }
            return View(model);
        }

        // 3. Connecte directement l'utilisateur
        await ConnecterAsync(user, seSouvenir: false);
        TempData["Message"] = $"Bienvenue {model.Prenom}, votre compte a été créé. Choisissez votre première formation !";
        return RedirectToAction("Index", "Formations");
    }

    // ---------- CONNEXION ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Après 5 échecs, le compte est bloqué 5 minutes (voir CompteService).
        var (user, erreur) = await _comptes.VerifierConnexionAsync(model.Email, model.Password);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, erreur!);
            return View(model);
        }

        await ConnecterAsync(user, model.RememberMe);

        // Retour à la page demandée, seulement si c'est une adresse de notre site (sécurité)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        // Sinon, chaque rôle arrive sur son espace
        return user.Role switch
        {
            Roles.Admin => RedirectToAction("Index", "Dashboard"),
            Roles.Formateur => RedirectToAction("Index", "EspaceFormateur"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    // Crée le cookie de connexion. Les claims sont les informations gardées dans le cookie (chiffré).
    private Task ConnecterAsync(Utilisateur user, bool seSouvenir)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id), // lu par BaseController.UserId
            new(ClaimTypes.Name, user.Email),        // User.Identity.Name
            new(ClaimTypes.Role, user.Role)          // utilisé par [Authorize(Roles = ...)]
        };
        var identite = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identite),
            // IsPersistent : le cookie reste après la fermeture du navigateur
            new AuthenticationProperties { IsPersistent = seSouvenir });
    }

    // ---------- DÉCONNEXION ----------

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // Page affichée quand un utilisateur connecté n'a pas le bon rôle
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
