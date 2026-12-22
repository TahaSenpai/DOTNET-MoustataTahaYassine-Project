using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.ViewModels;

// Données du formulaire de connexion. Aucune table associée.
public class LoginViewModel
{
    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Email invalide")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Se souvenir de moi")]
    public bool RememberMe { get; set; }

    // Page à laquelle revenir après la connexion
    public string? ReturnUrl { get; set; }
}
