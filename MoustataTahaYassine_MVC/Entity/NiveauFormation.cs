using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.Entity;

// Niveau d'une formation. Stocké en texte dans la base (voir AppDbContext).
public enum NiveauFormation
{
    [Display(Name = "Débutant")]
    Debutant,

    [Display(Name = "Intermédiaire")]
    Intermediaire,

    [Display(Name = "Avancé")]
    Avance
}
