using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Entity;

// Un compte de connexion. L'email sert d'identifiant.
// Les informations personnelles sont dans Etudiant ou Formateur, reliés par UserId.
[Index(nameof(Email), IsUnique = true)]
public class Utilisateur
{
    [StringLength(450)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;

    // Jamais le mot de passe en clair : seulement son empreinte (voir MotDePasseHasher).
    [Required]
    [StringLength(200)]
    public string MotDePasseHash { get; set; } = string.Empty;

    // Admin, Formateur ou Etudiant (voir Data/Roles.cs).
    [Required]
    [StringLength(20)]
    public string Role { get; set; } = string.Empty;

    // Protection contre les essais répétés : 5 échecs -> compte bloqué 5 minutes.
    public int EchecsConnexion { get; set; }
    public DateTime? BloqueJusqua { get; set; }
}
