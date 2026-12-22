using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IFormateurService
{
    Task<List<FormateurListeItem>> ListerAsync(string? recherche);
    Task<Formateur?> DetailsAsync(int id);
    Task<FormateurFormViewModel?> FormulaireModificationAsync(int id);
    Task<ResultatOperation> CreerAsync(FormateurFormViewModel model);
    Task<ResultatOperation> ModifierAsync(FormateurFormViewModel model);
    Task<ResultatOperation> SupprimerAsync(int id);
    Task<EspaceFormateurViewModel?> EspaceAsync(string userId);
    Task<InscritsFormationViewModel?> InscritsAsync(int formationId, string userId);
}

public class FormateurService : IFormateurService
{
    private readonly AppDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public FormateurService(AppDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public Task<List<FormateurListeItem>> ListerAsync(string? recherche)
    {
        var requete = _context.Formateurs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var mot = recherche.Trim();
            requete = requete.Where(f => f.Nom.Contains(mot) || f.Prenom.Contains(mot)
                                      || f.Email.Contains(mot) || f.Specialite.Contains(mot));
        }

        return requete
            .OrderBy(f => f.Nom).ThenBy(f => f.Prenom)
            .Select(f => new FormateurListeItem
            {
                Id = f.Id,
                NomComplet = f.Prenom + " " + f.Nom,
                Email = f.Email,
                Specialite = f.Specialite,
                NbFormations = f.Formations.Count,
                NbEtudiants = f.Formations.SelectMany(fo => fo.Inscriptions)
                                .Count(i => i.Statut == StatutInscription.Validee),
                ACompte = f.UserId != null
            })
            .ToListAsync();
    }

    public Task<Formateur?> DetailsAsync(int id) =>
        _context.Formateurs.AsNoTracking()
            .Include(f => f.Formations).ThenInclude(fo => fo.Inscriptions)
            .Include(f => f.Formations).ThenInclude(fo => fo.Categorie)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == id);

    public Task<FormateurFormViewModel?> FormulaireModificationAsync(int id) =>
        _context.Formateurs.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FormateurFormViewModel
            {
                Id = f.Id,
                Nom = f.Nom,
                Prenom = f.Prenom,
                Email = f.Email,
                Specialite = f.Specialite
            })
            .FirstOrDefaultAsync();

    // Crée le compte de connexion (rôle Formateur) ET le profil, dans une même transaction :
    // si une étape échoue, rien n'est enregistré.
    public async Task<ResultatOperation> CreerAsync(FormateurFormViewModel model)
    {
        var email = model.Email.Trim();
        if (await _context.Formateurs.AnyAsync(f => f.Email == email))
        {
            return ResultatOperation.Echec($"Un formateur utilise déjà l'email {email}.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var resultat = await _userManager.CreateAsync(user, model.MotDePasse!);
        if (!resultat.Succeeded)
        {
            return ResultatOperation.Echec(string.Join(" ", resultat.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(user, Roles.Formateur);

        var formateur = new Formateur
        {
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            Email = email,
            Specialite = model.Specialite.Trim(),
            UserId = user.Id
        };
        _context.Formateurs.Add(formateur);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
        return ResultatOperation.Ok($"Formateur {formateur.Prenom} {formateur.Nom} créé. Il peut se connecter avec {email}.", formateur.Id);
    }

    public async Task<ResultatOperation> ModifierAsync(FormateurFormViewModel model)
    {
        var formateur = await _context.Formateurs.FindAsync(model.Id);
        if (formateur == null)
        {
            return ResultatOperation.Echec("Formateur introuvable.");
        }

        var email = model.Email.Trim();
        if (await _context.Formateurs.AnyAsync(f => f.Email == email && f.Id != model.Id))
        {
            return ResultatOperation.Echec($"Un autre formateur utilise déjà l'email {email}.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // L'email sert d'identifiant de connexion : on met aussi le compte à jour.
        var erreur = await _userManager.ChangerEmailAsync(formateur.UserId, formateur.Email, email);
        if (erreur != null)
        {
            return ResultatOperation.Echec(erreur);
        }

        formateur.Nom = model.Nom.Trim();
        formateur.Prenom = model.Prenom.Trim();
        formateur.Email = email;
        formateur.Specialite = model.Specialite.Trim();
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
        return ResultatOperation.Ok($"Formateur {formateur.Prenom} {formateur.Nom} modifié.", formateur.Id);
    }

    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var formateur = await _context.Formateurs.Include(f => f.Formations).FirstOrDefaultAsync(f => f.Id == id);
        if (formateur == null)
        {
            return ResultatOperation.Echec("Formateur introuvable.");
        }

        if (formateur.Formations.Count > 0)
        {
            return ResultatOperation.Echec(
                $"Impossible de supprimer {formateur.Prenom} {formateur.Nom} : il anime encore {formateur.Formations.Count} formation(s). Réaffectez-les d'abord.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var userId = formateur.UserId;
        _context.Formateurs.Remove(formateur);
        await _context.SaveChangesAsync();

        // Le compte de connexion n'a plus de raison d'exister.
        if (userId != null && await _userManager.FindByIdAsync(userId) is { } user)
        {
            await _userManager.DeleteAsync(user);
        }

        await transaction.CommitAsync();
        return ResultatOperation.Ok($"Formateur {formateur.Prenom} {formateur.Nom} supprimé.");
    }

    // ---------- Espace du formateur connecté ----------

    public async Task<EspaceFormateurViewModel?> EspaceAsync(string userId)
    {
        var formateur = await _context.Formateurs.AsNoTracking().FirstOrDefaultAsync(f => f.UserId == userId);
        if (formateur == null)
        {
            return null;
        }

        var formations = await _context.Formations.AsNoTracking()
            .Where(f => f.FormateurId == formateur.Id)
            .OrderBy(f => f.Intitule)
            .Select(FormationService.VersCarte)
            .ToListAsync();

        var inscriptions = _context.Inscriptions.Where(i => i.Formation!.FormateurId == formateur.Id);

        return new EspaceFormateurViewModel
        {
            Formateur = formateur,
            Formations = formations,
            TotalInscritsValides = await inscriptions.CountAsync(i => i.Statut == StatutInscription.Validee),
            TotalEnAttente = await inscriptions.CountAsync(i => i.Statut == StatutInscription.EnAttente),
            NoteMoyenne = await _context.Evaluations
                .Where(e => e.Formation!.FormateurId == formateur.Id)
                .AverageAsync(e => (double?)e.Note),
            ProchainesSessions = await _context.Sessions.AsNoTracking()
                .Include(s => s.Formation)
                .Where(s => s.Formation!.FormateurId == formateur.Id && s.DateFin >= DateTime.Now)
                .OrderBy(s => s.DateDebut)
                .Take(6)
                .ToListAsync()
        };
    }

    // Liste des inscrits d'une formation, uniquement si elle appartient au formateur connecté.
    public async Task<InscritsFormationViewModel?> InscritsAsync(int formationId, string userId)
    {
        var formation = await _context.Formations.AsNoTracking()
            .Include(f => f.Categorie)
            .FirstOrDefaultAsync(f => f.Id == formationId && f.Formateur!.UserId == userId);
        if (formation == null)
        {
            return null;
        }

        return new InscritsFormationViewModel
        {
            Formation = formation,
            Inscriptions = await _context.Inscriptions.AsNoTracking()
                .Include(i => i.Etudiant)
                .Where(i => i.FormationId == formationId)
                .OrderBy(i => i.Statut).ThenBy(i => i.Etudiant!.Nom)
                .ToListAsync()
        };
    }
}
