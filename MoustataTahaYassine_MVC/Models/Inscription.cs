using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Models;

// Un étudiant ne peut s'inscrire qu'une seule fois à une même formation.
[Index(nameof(EtudiantId), nameof(FormationId), IsUnique = true)]
public class Inscription
{
    public int Id { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date d'inscription")]
    public DateTime DateInscription { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Le statut est obligatoire")]
    public StatutInscription Statut { get; set; } = StatutInscription.EnAttente;

    [Display(Name = "Étudiant")]
    public int EtudiantId { get; set; }
    public Etudiant? Etudiant { get; set; }

    [Display(Name = "Formation")]
    public int FormationId { get; set; }
    public Formation? Formation { get; set; }
}
