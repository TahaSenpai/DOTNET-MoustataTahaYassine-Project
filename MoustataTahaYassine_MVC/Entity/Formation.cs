using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoustataTahaYassine_MVC.Entity;

public class Formation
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
    public int DureeEnHeures { get; set; }

    [Range(0, 100000, ErrorMessage = "Le prix doit être entre 0 et 100000")]
    [Column(TypeName = "decimal(18,2)")]
    [DataType(DataType.Currency)]
    public decimal Prix { get; set; }

    [Display(Name = "Niveau")]
    public NiveauFormation Niveau { get; set; } = NiveauFormation.Debutant;

    // Nombre maximum d'étudiants inscrits (inscriptions en attente ou validées).
    [Range(1, 500, ErrorMessage = "La capacité doit être entre 1 et 500 places")]
    [Display(Name = "Capacité (places)")]
    public int CapaciteMax { get; set; } = 20;

    [Display(Name = "Date de création")]
    public DateTime DateCreation { get; set; } = DateTime.Now;

    [Display(Name = "Formateur")]
    public int FormateurId { get; set; }
    public Formateur? Formateur { get; set; }

    // Une formation peut ne pas avoir de catégorie (« Sans catégorie »).
    [Display(Name = "Catégorie")]
    public int? CategorieId { get; set; }
    public Categorie? Categorie { get; set; }

    public List<Inscription> Inscriptions { get; set; } = new();
    public List<Session> Sessions { get; set; } = new();
    public List<Evaluation> Evaluations { get; set; } = new();
}
