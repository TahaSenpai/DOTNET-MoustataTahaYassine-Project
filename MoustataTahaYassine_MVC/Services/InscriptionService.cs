using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IInscriptionService
{
    Task<ResultatOperation> InscrireAsync(string userId, int formationId);
    Task<ResultatOperation> AnnulerAsync(string userId, int inscriptionId);
    Task<ResultatOperation> ChangerStatutAsync(int inscriptionId, StatutInscription statut);
    Task<InscriptionsAdminViewModel> ListerAsync(InscriptionsAdminViewModel filtre, int taillePage = 12);
    Task<MesInscriptionsViewModel> MesInscriptionsAsync(string userId);
}

public class InscriptionService : IInscriptionService
{
    private readonly AppDbContext _context;

    public InscriptionService(AppDbContext context)
    {
        _context = context;
    }

    // Inscription d'un étudiant connecté à une formation (statut : En attente).
    public async Task<ResultatOperation> InscrireAsync(string userId, int formationId)
    {
        var etudiant = await _context.Etudiants.FirstOrDefaultAsync(e => e.UserId == userId);
        if (etudiant == null)
        {
            return ResultatOperation.Echec("Votre compte n'est lié à aucun profil étudiant.");
        }

        var formation = await _context.Formations.FindAsync(formationId);
        if (formation == null)
        {
            return ResultatOperation.Echec("Formation introuvable.");
        }

        var existante = await _context.Inscriptions
            .FirstOrDefaultAsync(i => i.EtudiantId == etudiant.Id && i.FormationId == formationId);

        if (existante is { Statut: StatutInscription.EnAttente or StatutInscription.Validee })
        {
            return ResultatOperation.Echec("Vous êtes déjà inscrit à cette formation.");
        }

        if (!await ADesPlacesAsync(formation))
        {
            return ResultatOperation.Echec($"La formation « {formation.Intitule} » est complète.");
        }

        if (existante != null)
        {
            // Une seule ligne par étudiant et par formation (index unique) :
            // après une annulation ou un refus, on réactive la même inscription.
            existante.Statut = StatutInscription.EnAttente;
            existante.DateInscription = DateTime.Now;
        }
        else
        {
            _context.Inscriptions.Add(new Inscription
            {
                EtudiantId = etudiant.Id,
                FormationId = formationId,
                Statut = StatutInscription.EnAttente,
                DateInscription = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        return ResultatOperation.Ok($"Demande d'inscription à « {formation.Intitule} » envoyée. Elle sera validée par l'administration.");
    }

    // L'étudiant annule sa propre inscription.
    public async Task<ResultatOperation> AnnulerAsync(string userId, int inscriptionId)
    {
        var inscription = await _context.Inscriptions
            .Include(i => i.Formation)
            .FirstOrDefaultAsync(i => i.Id == inscriptionId && i.Etudiant!.UserId == userId);

        if (inscription == null)
        {
            return ResultatOperation.Echec("Inscription introuvable.");
        }

        if (inscription.Statut is StatutInscription.Annulee or StatutInscription.Refusee)
        {
            return ResultatOperation.Echec("Cette inscription n'est plus active.");
        }

        inscription.Statut = StatutInscription.Annulee;
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok($"Inscription à « {inscription.Formation!.Intitule} » annulée.");
    }

    // Validation / refus par l'administrateur.
    public async Task<ResultatOperation> ChangerStatutAsync(int inscriptionId, StatutInscription statut)
    {
        var inscription = await _context.Inscriptions
            .Include(i => i.Formation)
            .Include(i => i.Etudiant)
            .FirstOrDefaultAsync(i => i.Id == inscriptionId);

        if (inscription == null)
        {
            return ResultatOperation.Echec("Inscription introuvable.");
        }

        if (inscription.Statut == statut)
        {
            return ResultatOperation.Ok("Aucun changement.");
        }

        // Réactiver une inscription refusée ou annulée reprend une place : on vérifie qu'il en reste.
        var reprendUnePlace = inscription.Statut is StatutInscription.Refusee or StatutInscription.Annulee
                              && statut is StatutInscription.EnAttente or StatutInscription.Validee;
        if (reprendUnePlace && !await ADesPlacesAsync(inscription.Formation!))
        {
            return ResultatOperation.Echec($"La formation « {inscription.Formation!.Intitule} » est complète.");
        }

        inscription.Statut = statut;
        await _context.SaveChangesAsync();

        var nom = $"{inscription.Etudiant!.Prenom} {inscription.Etudiant.Nom}";
        return ResultatOperation.Ok($"Inscription de {nom} à « {inscription.Formation!.Intitule} » : {statut switch
        {
            StatutInscription.Validee => "validée",
            StatutInscription.Refusee => "refusée",
            StatutInscription.Annulee => "annulée",
            _ => "remise en attente"
        }}.");
    }

    public async Task<InscriptionsAdminViewModel> ListerAsync(InscriptionsAdminViewModel filtre, int taillePage = 12)
    {
        var requete = _context.Inscriptions.AsNoTracking()
            .Include(i => i.Etudiant)
            .Include(i => i.Formation)
            .AsQueryable();

        if (filtre.FormationId.HasValue)
        {
            requete = requete.Where(i => i.FormationId == filtre.FormationId);
        }

        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            var mot = filtre.Recherche.Trim();
            requete = requete.Where(i => i.Etudiant!.Nom.Contains(mot) || i.Etudiant.Prenom.Contains(mot)
                                      || i.Etudiant.Email.Contains(mot));
        }

        // Compteurs par statut (avant le filtre sur le statut, pour les onglets)
        filtre.ParStatut = (await requete
                .GroupBy(i => i.Statut)
                .Select(g => new { Statut = g.Key, Nb = g.Count() })
                .ToListAsync())
            .ToDictionary(x => x.Statut, x => x.Nb);

        if (filtre.Statut.HasValue)
        {
            requete = requete.Where(i => i.Statut == filtre.Statut);
        }

        filtre.Inscriptions = await ListePaginee<Inscription>.CreerAsync(
            requete.OrderByDescending(i => i.DateInscription), filtre.Page, taillePage);

        filtre.Formations = await _context.Formations.AsNoTracking().OrderBy(f => f.Intitule).ToListAsync();
        return filtre;
    }

    public async Task<MesInscriptionsViewModel> MesInscriptionsAsync(string userId)
    {
        var etudiant = await _context.Etudiants.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId);
        if (etudiant == null)
        {
            return new MesInscriptionsViewModel();
        }

        var items = await _context.Inscriptions.AsNoTracking()
            .Where(i => i.EtudiantId == etudiant.Id)
            .OrderByDescending(i => i.DateInscription)
            .Select(i => new MonInscriptionItem
            {
                Inscription = i,
                Evaluation = _context.Evaluations.FirstOrDefault(e => e.EtudiantId == etudiant.Id && e.FormationId == i.FormationId),
                ProchaineSession = i.Formation!.Sessions.Where(s => s.DateDebut >= DateTime.Now).Min(s => (DateTime?)s.DateDebut)
            })
            .ToListAsync();

        // Charge la formation (et son formateur) de chaque inscription
        var formationIds = items.Select(x => x.Inscription.FormationId).Distinct().ToList();
        var formations = await _context.Formations.AsNoTracking()
            .Include(f => f.Formateur)
            .Include(f => f.Categorie)
            .Where(f => formationIds.Contains(f.Id))
            .ToDictionaryAsync(f => f.Id);
        foreach (var item in items)
        {
            item.Inscription.Formation = formations[item.Inscription.FormationId];
        }

        return new MesInscriptionsViewModel { Etudiant = etudiant, Inscriptions = items };
    }

    private async Task<bool> ADesPlacesAsync(Formation formation)
    {
        var occupees = await _context.Inscriptions
            .Where(i => i.FormationId == formation.Id)
            .CountAsync(FormationService.OccupeUnePlace);
        return occupees < formation.CapaciteMax;
    }
}
