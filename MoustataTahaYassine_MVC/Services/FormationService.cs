using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IFormationService
{
    Task<CatalogueViewModel> CatalogueAsync(CatalogueViewModel filtre, int taillePage = 9);
    Task<List<FormationCarteViewModel>> PopulairesAsync(int nombre);
    Task<FormationDetailsViewModel?> DetailsAsync(int id, string? userId);
    Task<FormationFormViewModel> NouveauFormulaireAsync();
    Task<FormationFormViewModel?> FormulaireModificationAsync(int id);
    Task RemplirListesAsync(FormationFormViewModel model);
    Task<ResultatOperation> EnregistrerAsync(FormationFormViewModel model);
    Task<ResultatOperation> SupprimerAsync(int id);
}

public class FormationService : IFormationService
{
    private readonly AppDbContext _context;

    public FormationService(AppDbContext context)
    {
        _context = context;
    }

    // Une inscription « occupe une place » tant qu'elle est en attente ou validée.
    public static readonly Expression<Func<Inscription, bool>> OccupeUnePlace =
        i => i.Statut == StatutInscription.EnAttente || i.Statut == StatutInscription.Validee;

    // Projection Formation -> carte du catalogue, traduite en une seule requête SQL.
    public static readonly Expression<Func<Formation, FormationCarteViewModel>> VersCarte = f => new FormationCarteViewModel
    {
        Id = f.Id,
        Intitule = f.Intitule,
        Description = f.Description,
        Categorie = f.Categorie != null ? f.Categorie.Nom : null,
        Icone = f.Categorie != null ? f.Categorie.Icone : "journal-bookmark",
        Niveau = f.Niveau,
        DureeEnHeures = f.DureeEnHeures,
        Prix = f.Prix,
        Formateur = f.Formateur!.Prenom + " " + f.Formateur.Nom,
        CapaciteMax = f.CapaciteMax,
        NbInscrits = f.Inscriptions.Count(i => i.Statut == StatutInscription.EnAttente || i.Statut == StatutInscription.Validee),
        NoteMoyenne = f.Evaluations.Average(e => (double?)e.Note),
        NbAvis = f.Evaluations.Count,
        ProchaineSession = f.Sessions.Where(s => s.DateDebut >= DateTime.Now).Min(s => (DateTime?)s.DateDebut)
    };

    public async Task<CatalogueViewModel> CatalogueAsync(CatalogueViewModel filtre, int taillePage = 9)
    {
        IQueryable<Formation> requete = _context.Formations.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            var mot = filtre.Recherche.Trim();
            requete = requete.Where(f => f.Intitule.Contains(mot)
                                      || f.Description.Contains(mot)
                                      || f.Formateur!.Nom.Contains(mot)
                                      || f.Formateur.Prenom.Contains(mot));
        }

        if (filtre.CategorieId.HasValue)
        {
            requete = requete.Where(f => f.CategorieId == filtre.CategorieId);
        }

        if (filtre.Niveau.HasValue)
        {
            requete = requete.Where(f => f.Niveau == filtre.Niveau);
        }

        requete = filtre.Tri switch
        {
            "prix-asc" => requete.OrderBy(f => f.Prix),
            "prix-desc" => requete.OrderByDescending(f => f.Prix),
            "note" => requete.OrderByDescending(f => f.Evaluations.Average(e => (double?)e.Note)),
            "titre" => requete.OrderBy(f => f.Intitule),
            _ => requete.OrderByDescending(f => f.DateCreation)
        };

        filtre.Formations = await ListePaginee<FormationCarteViewModel>.CreerAsync(requete.Select(VersCarte), filtre.Page, taillePage);
        filtre.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Nom).ToListAsync();
        return filtre;
    }

    public Task<List<FormationCarteViewModel>> PopulairesAsync(int nombre) =>
        _context.Formations.AsNoTracking()
            .OrderByDescending(f => f.Inscriptions.Count(i => i.Statut == StatutInscription.Validee))
            .ThenByDescending(f => f.DateCreation)
            .Select(VersCarte)
            .Take(nombre)
            .ToListAsync();

    public async Task<FormationDetailsViewModel?> DetailsAsync(int id, string? userId)
    {
        var formation = await _context.Formations.AsNoTracking()
            .Include(f => f.Formateur)
            .Include(f => f.Categorie)
            .Include(f => f.Sessions.OrderBy(s => s.DateDebut))
            .Include(f => f.Evaluations.OrderByDescending(e => e.DateEvaluation))
                .ThenInclude(e => e.Etudiant)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == id);

        if (formation == null)
        {
            return null;
        }

        var model = new FormationDetailsViewModel
        {
            Formation = formation,
            NbInscrits = await _context.Inscriptions.Where(i => i.FormationId == id).CountAsync(OccupeUnePlace),
            NoteMoyenne = formation.Evaluations.Count > 0 ? formation.Evaluations.Average(e => e.Note) : null,
            NouvelleEvaluation = new EvaluationFormViewModel { FormationId = id }
        };

        // Situation de l'étudiant connecté (inscrit ? avis déjà donné ?)
        if (userId != null)
        {
            var etudiantId = await _context.Etudiants
                .Where(e => e.UserId == userId)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();

            if (etudiantId.HasValue)
            {
                model.EstEtudiant = true;
                model.InscriptionEtudiant = await _context.Inscriptions.AsNoTracking()
                    .FirstOrDefaultAsync(i => i.FormationId == id && i.EtudiantId == etudiantId);
                model.EvaluationEtudiant = formation.Evaluations.FirstOrDefault(e => e.EtudiantId == etudiantId);

                if (model.EvaluationEtudiant != null)
                {
                    model.NouvelleEvaluation.Note = model.EvaluationEtudiant.Note;
                    model.NouvelleEvaluation.Commentaire = model.EvaluationEtudiant.Commentaire;
                }
            }
        }

        return model;
    }

    public async Task<FormationFormViewModel> NouveauFormulaireAsync()
    {
        var model = new FormationFormViewModel();
        await RemplirListesAsync(model);
        return model;
    }

    public async Task<FormationFormViewModel?> FormulaireModificationAsync(int id)
    {
        var f = await _context.Formations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (f == null)
        {
            return null;
        }

        var model = new FormationFormViewModel
        {
            Id = f.Id,
            Intitule = f.Intitule,
            Description = f.Description,
            DureeEnHeures = f.DureeEnHeures,
            Prix = f.Prix,
            Niveau = f.Niveau,
            CapaciteMax = f.CapaciteMax,
            FormateurId = f.FormateurId,
            CategorieId = f.CategorieId
        };
        await RemplirListesAsync(model);
        return model;
    }

    // Listes déroulantes du formulaire (formateurs et catégories).
    public async Task RemplirListesAsync(FormationFormViewModel model)
    {
        model.Formateurs = await _context.Formateurs.AsNoTracking()
            .OrderBy(f => f.Nom).ThenBy(f => f.Prenom)
            .Select(f => new SelectListItem($"{f.Prenom} {f.Nom} — {f.Specialite}", f.Id.ToString()))
            .ToListAsync();

        model.Categories = await _context.Categories.AsNoTracking()
            .OrderBy(c => c.Nom)
            .Select(c => new SelectListItem(c.Nom, c.Id.ToString()))
            .ToListAsync();
    }

    public async Task<ResultatOperation> EnregistrerAsync(FormationFormViewModel model)
    {
        if (!await _context.Formateurs.AnyAsync(f => f.Id == model.FormateurId))
        {
            return ResultatOperation.Echec("Le formateur choisi n'existe pas.");
        }

        if (model.CategorieId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == model.CategorieId))
        {
            return ResultatOperation.Echec("La catégorie choisie n'existe pas.");
        }

        Formation formation;
        if (model.Id == 0)
        {
            formation = new Formation();
            _context.Formations.Add(formation);
        }
        else
        {
            var existante = await _context.Formations.FindAsync(model.Id);
            if (existante == null)
            {
                return ResultatOperation.Echec("Formation introuvable.");
            }
            formation = existante;

            // La capacité ne peut pas descendre sous le nombre de places déjà occupées.
            var occupees = await _context.Inscriptions.Where(i => i.FormationId == model.Id).CountAsync(OccupeUnePlace);
            if (model.CapaciteMax < occupees)
            {
                return ResultatOperation.Echec($"Impossible : {occupees} places sont déjà occupées pour cette formation.");
            }
        }

        formation.Intitule = model.Intitule.Trim();
        formation.Description = model.Description.Trim();
        formation.DureeEnHeures = model.DureeEnHeures;
        formation.Prix = model.Prix;
        formation.Niveau = model.Niveau;
        formation.CapaciteMax = model.CapaciteMax;
        formation.FormateurId = model.FormateurId!.Value;
        formation.CategorieId = model.CategorieId;

        await _context.SaveChangesAsync();
        return ResultatOperation.Ok(
            model.Id == 0 ? $"Formation « {formation.Intitule} » créée." : $"Formation « {formation.Intitule} » modifiée.",
            formation.Id);
    }

    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var formation = await _context.Formations.FindAsync(id);
        if (formation == null)
        {
            return ResultatOperation.Echec("Formation introuvable.");
        }

        // Règle métier (et contrainte Restrict en base) : pas de suppression si des étudiants y sont inscrits.
        var nbInscriptions = await _context.Inscriptions.CountAsync(i => i.FormationId == id);
        if (nbInscriptions > 0)
        {
            return ResultatOperation.Echec(
                $"Impossible de supprimer « {formation.Intitule} » : {nbInscriptions} inscription(s) y sont liées.");
        }

        var avis = _context.Evaluations.Where(e => e.FormationId == id);
        _context.Evaluations.RemoveRange(avis);
        _context.Formations.Remove(formation); // les sessions sont supprimées en cascade
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok($"Formation « {formation.Intitule} » supprimée.");
    }
}
