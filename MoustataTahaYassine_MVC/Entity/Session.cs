using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.Entity;

// Une séance planifiée d'une formation (date, horaire, salle).
// Relation 1-N : une formation a plusieurs sessions.
public class Session
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Le titre doit contenir entre 3 et 100 caractères")]
    public string Titre { get; set; } = string.Empty;

    [Display(Name = "Début")]
    public DateTime DateDebut { get; set; }

    [Display(Name = "Fin")]
    public DateTime DateFin { get; set; }

    [Required(ErrorMessage = "La salle est obligatoire")]
    [StringLength(60)]
    public string Salle { get; set; } = string.Empty;

    [Display(Name = "Formation")]
    public int FormationId { get; set; }
    public Formation? Formation { get; set; }
}
