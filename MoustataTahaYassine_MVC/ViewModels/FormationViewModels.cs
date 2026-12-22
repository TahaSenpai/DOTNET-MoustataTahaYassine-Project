using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.ViewModels;

// Une formation telle qu'affichée dans le catalogue (carte) ou dans la liste d'administration.
public class FormationCarteViewModel
{
    public int Id { get; set; }
    public string Intitule { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Categorie { get; set; }
    public string Icone { get; set; } = "journal-bookmark";
    public NiveauFormation Niveau { get; set; }
    public int DureeEnHeures { get; set; }
    public decimal Prix { get; set; }
    public string Formateur { get; set; } = string.Empty;
    public int CapaciteMax { get; set; }
    public int NbInscrits { get; set; }
    public double? NoteMoyenne { get; set; }
    public int NbAvis { get; set; }
    public DateTime? ProchaineSession { get; set; }

    public int PlacesRestantes => Math.Max(0, CapaciteMax - NbInscrits);
    public bool Complet => PlacesRestantes == 0;
}

// Catalogue : filtres saisis par l'utilisateur + résultats.
public class CatalogueViewModel
{
    [Display(Name = "Rechercher")]
    public string? Recherche { get; set; }

    [Display(Name = "Catégorie")]
    public int? CategorieId { get; set; }

    public NiveauFormation? Niveau { get; set; }

    // "recent", "prix-asc", "prix-desc", "note", "titre"
    public string Tri { get; set; } = "recent";

    public int Page { get; set; } = 1;

    public ListePaginee<FormationCarteViewModel> Formations { get; set; } = new();
    public List<Categorie> Categories { get; set; } = new();
}

// Page de détail d'une formation.
public class FormationDetailsViewModel
{
    public Formation Formation { get; set; } = null!;
    public int NbInscrits { get; set; }
    public int PlacesRestantes => Math.Max(0, Formation.CapaciteMax - NbInscrits);
    public double? NoteMoyenne { get; set; }

    // Situation de l'étudiant connecté vis-à-vis de cette formation (null = pas inscrit)
    public bool EstEtudiant { get; set; }
    public Inscription? InscriptionEtudiant { get; set; }
    public Evaluation? EvaluationEtudiant { get; set; }
    public bool PeutEvaluer => InscriptionEtudiant?.Statut == StatutInscription.Validee;

    public EvaluationFormViewModel NouvelleEvaluation { get; set; } = new();
}

// Formulaire de création / modification d'une formation (Admin).
public class FormationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "L'intitulé est obligatoire")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "L'intitulé doit contenir entre 3 et 100 caractères")]
    [Display(Name = "Intitulé")]
    public string Intitule { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire")]
    [StringLength(1000, ErrorMessage = "La description ne doit pas dépasser 1000 caractères")]
    [DataType(DataType.MultilineText)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 500, ErrorMessage = "La durée doit être entre 1 et 500 heures")]
    [Display(Name = "Durée (heures)")]
    public int DureeEnHeures { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Le prix doit être entre 0 et 100000")]
    public decimal Prix { get; set; }

    public NiveauFormation Niveau { get; set; }

    [Range(1, 500, ErrorMessage = "La capacité doit être entre 1 et 500 places")]
    [Display(Name = "Capacité (places)")]
    public int CapaciteMax { get; set; } = 20;

    [Required(ErrorMessage = "Choisissez un formateur")]
    [Display(Name = "Formateur")]
    public int? FormateurId { get; set; }

    [Display(Name = "Catégorie")]
    public int? CategorieId { get; set; }

    // Listes déroulantes (remplies par le service, jamais envoyées par le formulaire)
    public List<SelectListItem> Formateurs { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
}

// Formulaire d'une session (séance planifiée).
public class SessionFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int FormationId { get; set; }
    public string FormationIntitule { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le titre est obligatoire")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Le titre doit contenir entre 3 et 100 caractères")]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date de début est obligatoire")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Début")]
    public DateTime? DateDebut { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Fin")]
    public DateTime? DateFin { get; set; }

    [Required(ErrorMessage = "La salle est obligatoire")]
    [StringLength(60)]
    public string Salle { get; set; } = string.Empty;

    // Règle qui concerne deux champs : impossible avec une simple Data Annotation.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateDebut.HasValue && DateFin.HasValue && DateFin <= DateDebut)
        {
            yield return new ValidationResult("La fin doit être après le début.", new[] { nameof(DateFin) });
        }
    }
}

// Formulaire d'avis d'un étudiant.
public class EvaluationFormViewModel
{
    public int FormationId { get; set; }

    [Range(1, 5, ErrorMessage = "Choisissez une note entre 1 et 5")]
    public int Note { get; set; } = 5;

    [StringLength(500, ErrorMessage = "Le commentaire ne doit pas dépasser 500 caractères")]
    public string? Commentaire { get; set; }
}
