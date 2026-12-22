using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.Models;

// Liste fermée des statuts possibles d'une inscription.
// Stockée en texte dans la base (voir AppDbContext.OnModelCreating).
public enum StatutInscription
{
    [Display(Name = "En attente")]
    EnAttente,

    [Display(Name = "Validée")]
    Validee,

    [Display(Name = "Refusée")]
    Refusee,

    [Display(Name = "Annulée")]
    Annulee
}
