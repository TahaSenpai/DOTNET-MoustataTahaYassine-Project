using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Gère la connexion, l'inscription et la déconnexion avec ASP.NET Identity.
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly AppDbContext _context;

    // Les 3 services sont fournis automatiquement par l'injection de dépendances (Program.cs)
    public AccountController(UserManager<IdentityUser> userManager,
                             SignInManager<IdentityUser> signInManager,
                             AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    // ---------- INSCRIPTION ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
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

        // 2. Crée le compte de connexion (table AspNetUsers)
        var user = new IdentityUser { UserName = model.Email, Email = model.Email };
        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            // Affiche les erreurs d'Identity (email déjà utilisé, mot de passe trop faible...)
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // 3. Donne le rôle Etudiant au nouveau compte
        await _userManager.AddToRoleAsync(user, Roles.Etudiant);

        // 4. Crée le profil Etudiant (table Etudiants) relié au compte par UserId
        var etudiant = new Etudiant
        {
            Nom = model.Nom,
            Prenom = model.Prenom,
            Email = model.Email,
            Telephone = model.Telephone,
            DateNaissance = model.DateNaissance!.Value,
            UserId = user.Id
        };
        _context.Etudiants.Add(etudiant);
        await _context.SaveChangesAsync();

        // 5. Connecte directement l'utilisateur
        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Message"] = $"Bienvenue {model.Prenom}, votre compte a été créé.";
        return RedirectToAction("Index", "Home");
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

        // Le nom d'utilisateur est l'email (voir Register)
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded)
        {
            // Retour à la page demandée, seulement si c'est une adresse de notre site (sécurité)
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }
            return RedirectToAction("Index", "Home");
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
