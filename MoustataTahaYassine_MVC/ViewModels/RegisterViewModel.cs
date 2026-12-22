using System.ComponentModel.DataAnnotations;
using MoustataTahaYassine_MVC.Models;

namespace MoustataTahaYassine_MVC.ViewModels;

// Formulaire d'inscription d'un étudiant.
// Il mélange des champs du compte (Email, mot de passe) et du profil Etudiant
// (nom, prénom...). Le mot de passe et sa confirmation n'existent dans aucune table :
// c'est pour ça qu'on utilise un ViewModel et pas directement le Model Etudiant.
public class RegisterViewModel
{
    [Required(ErrorMessage = "Le nom est obligatoire")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 50 caractères")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Le prénom doit contenir entre 2 et 50 caractères")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Email invalide")]
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le téléphone est obligatoire")]
    [Phone(ErrorMessage = "Numéro de téléphone invalide")]
    [Display(Name = "Téléphone")]
    public string Telephone { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de naissance est obligatoire")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de naissance")]
    [AgeMinimum(16)]
    public DateTime? DateNaissance { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmation est obligatoire")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les deux mots de passe ne correspondent pas")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
