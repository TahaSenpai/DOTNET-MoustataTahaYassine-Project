using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Models;

[Index(nameof(Email), IsUnique = true)]
[Index(nameof(UserId), IsUnique = true)] // un compte = un seul profil
public class Formateur
{
    public int Id { get; set; }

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

    [Required(ErrorMessage = "La spécialité est obligatoire")]
    [StringLength(100)]
    [Display(Name = "Spécialité")]
    public string Specialite { get; set; } = string.Empty;

    // Lien vers le compte de connexion (table AspNetUsers d'Identity).
    // Permet de savoir quel formateur est connecté et d'afficher SES formations.
    public string? UserId { get; set; }
    public IdentityUser? User { get; set; }

    public List<Formation> Formations { get; set; } = new();
}