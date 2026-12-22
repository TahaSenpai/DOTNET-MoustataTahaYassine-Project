using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Entity;

// Avis d'un étudiant sur une formation qu'il a suivie (inscription validée).
// Un étudiant ne donne qu'un seul avis par formation.
[Index(nameof(EtudiantId), nameof(FormationId), IsUnique = true)]
public class Evaluation
{
    public int Id { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5")]
    public int Note { get; set; }

    [StringLength(500, ErrorMessage = "Le commentaire ne doit pas dépasser 500 caractères")]
    public string? Commentaire { get; set; }

    [Display(Name = "Date")]
    public DateTime DateEvaluation { get; set; } = DateTime.Now;

    public int EtudiantId { get; set; }
    public Etudiant? Etudiant { get; set; }

    public int FormationId { get; set; }
    public Formation? Formation { get; set; }
}
