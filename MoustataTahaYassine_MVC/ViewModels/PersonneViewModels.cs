using System.ComponentModel.DataAnnotations;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Models;

namespace MoustataTahaYassine_MVC.ViewModels;

// ---------- Formateurs ----------

public class FormateurListeItem
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialite { get; set; } = string.Empty;
    public int NbFormations { get; set; }
    public int NbEtudiants { get; set; }
    public bool ACompte { get; set; }
}

// Création (avec mot de passe du compte) et modification (sans mot de passe) d'un formateur.
public class FormateurFormViewModel
{
    public int Id { get; set; }
    public bool EstCreation => Id == 0;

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

    [Required(ErrorMessage = "La spécialité est obligatoire")]
    [StringLength(100)]
    [Display(Name = "Spécialité")]
    public string Specialite { get; set; } = string.Empty;

    // Seulement à la création : vérifié dans le contrôleur.
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe du compte")]
    public string? MotDePasse { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les deux mots de passe ne correspondent pas")]
    [Display(Name = "Confirmer le mot de passe")]
    public string? ConfirmMotDePasse { get; set; }
}

// Espace du formateur connecté.
public class EspaceFormateurViewModel
{
    public Formateur Formateur { get; set; } = null!;
    public List<FormationCarteViewModel> Formations { get; set; } = new();
    public List<Session> ProchainesSessions { get; set; } = new();
    public int TotalInscritsValides { get; set; }
    public int TotalEnAttente { get; set; }
    public double? NoteMoyenne { get; set; }
}

// Liste des inscrits d'une formation (vue Formateur).
public class InscritsFormationViewModel
{
    public Formation Formation { get; set; } = null!;
    public List<Inscription> Inscriptions { get; set; } = new();
}

// ---------- Étudiants ----------

public class EtudiantListeItem
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public int NbInscriptions { get; set; }
    public int NbValidees { get; set; }
    public bool ACompte { get; set; }
}

public class EtudiantsIndexViewModel
{
    public string? Recherche { get; set; }
    public int Page { get; set; } = 1;
    public ListePaginee<EtudiantListeItem> Etudiants { get; set; } = new();
}

public class EtudiantFormViewModel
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
    [Display(Name = "Date de naissance")]
    [AgeMinimum(16)]
    public DateTime? DateNaissance { get; set; }
}

// ---------- Inscriptions ----------

public class InscriptionsAdminViewModel
{
    public StatutInscription? Statut { get; set; }

    [Display(Name = "Formation")]
    public int? FormationId { get; set; }

    public string? Recherche { get; set; }
    public int Page { get; set; } = 1;

    public ListePaginee<Inscription> Inscriptions { get; set; } = new();
    public List<Formation> Formations { get; set; } = new();
    public Dictionary<StatutInscription, int> ParStatut { get; set; } = new();
}

public class MonInscriptionItem
{
    public Inscription Inscription { get; set; } = null!;
    public Evaluation? Evaluation { get; set; }
    public DateTime? ProchaineSession { get; set; }
}

public class MesInscriptionsViewModel
{
    public Etudiant? Etudiant { get; set; }
    public List<MonInscriptionItem> Inscriptions { get; set; } = new();
}
