using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Gère la connexion, l'inscription et la déconnexion avec ASP.NET Identity.
public class AccountController : BaseController
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IEtudiantService _etudiants;

    // Les services sont fournis automatiquement par l'injection de dépendances (Program.cs)
    public AccountController(UserManager<IdentityUser> userManager,
                             SignInManager<IdentityUser> signInManager,
                             IEtudiantService etudiants)
    {
        _userManager = userManager;
        _signInManager = signInManager;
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
        await _signInManager.SignInAsync(user, isPersistent: false);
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

        // Le nom d'utilisateur est l'email (voir Register).
        // lockoutOnFailure : après 5 échecs, le compte est bloqué 5 minutes (voir Program.cs).
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Retour à la page demandée, seulement si c'est une adresse de notre site (sécurité)
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            // Sinon, chaque rôle arrive sur son espace
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null && await _userManager.IsInRoleAsync(user, Roles.Admin))
            {
                return RedirectToAction("Index", "Dashboard");
            }
            if (user != null && await _userManager.IsInRoleAsync(user, Roles.Formateur))
            {
                return RedirectToAction("Index", "EspaceFormateur");
            }
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Trop de tentatives échouées : votre compte est bloqué pendant 5 minutes.");
            return View(model);
        }

        // Message volontairement général : on ne dit pas si c'est l'email ou le mot de passe qui est faux
        ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect.");
        return View(model);
    }

    // ---------- DÉCONNEXION ----------

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Page affichée quand un utilisateur connecté n'a pas le bon rôle
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
