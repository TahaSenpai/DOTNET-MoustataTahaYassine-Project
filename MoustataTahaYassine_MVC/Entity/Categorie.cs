using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Entity;

// Domaine d'une formation (Développement Web, Data, Réseaux...).
// Relation 1-N : une catégorie regroupe plusieurs formations.
[Index(nameof(Nom), IsUnique = true)]
public class Categorie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 60 caractères")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "La description ne doit pas dépasser 300 caractères")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    // Nom d'une icône Bootstrap Icons (ex. "code-slash"), affichée dans le catalogue.
    [StringLength(40)]
    [Display(Name = "Icône")]
    public string Icone { get; set; } = "journal-bookmark";

    public List<Formation> Formations { get; set; } = new();
}
