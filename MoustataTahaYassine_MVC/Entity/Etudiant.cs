using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Models;

namespace MoustataTahaYassine_MVC.Entity;

[Index(nameof(Email), IsUnique = true)]
[Index(nameof(UserId), IsUnique = true)] // un compte = un seul profil
public class Etudiant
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

    [Required(ErrorMessage = "Le téléphone est obligatoire")]
    [Phone(ErrorMessage = "Numéro de téléphone invalide")]
    [Display(Name = "Téléphone")]
    public string Telephone { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de naissance est obligatoire")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date de naissance")]
    [AgeMinimum(16)]
    public DateTime DateNaissance { get; set; }

    // Lien vers le compte de connexion (table AspNetUsers d'Identity).
    // Permet de savoir quel étudiant est connecté.
    public string? UserId { get; set; }
    public IdentityUser? User { get; set; }

    public List<Inscription> Inscriptions { get; set; } = new();
    public List<Evaluation> Evaluations { get; set; } = new();
}