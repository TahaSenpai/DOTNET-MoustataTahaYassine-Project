using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IEtudiantService
{
    Task<(IdentityUser? User, List<string> Erreurs)> CreerCompteAsync(RegisterViewModel model);
    Task<EtudiantsIndexViewModel> ListerAsync(EtudiantsIndexViewModel filtre, int taillePage = 10);
    Task<Etudiant?> DetailsAsync(int id);
    Task<EtudiantFormViewModel?> FormulaireModificationAsync(int id);
    Task<ResultatOperation> ModifierAsync(EtudiantFormViewModel model);
    Task<ResultatOperation> SupprimerAsync(int id);
}

public class EtudiantService : IEtudiantService
{
    private readonly AppDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EtudiantService(AppDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Inscription publique : crée le compte (rôle Etudiant) et le profil dans une transaction.
    // Sans transaction, un échec à l'enregistrement du profil laisserait un compte sans profil.
    public async Task<(IdentityUser? User, List<string> Erreurs)> CreerCompteAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim();
        if (await _context.Etudiants.AnyAsync(e => e.Email == email))
        {
            return (null, new List<string> { $"L'email {email} est déjà utilisé." });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new IdentityUser { UserName = email, Email = email };
        var resultat = await _userManager.CreateAsync(user, model.Password);
        if (!resultat.Succeeded)
        {
            return (null, resultat.Errors.Select(e => e.Description).ToList());
        }

        await _userManager.AddToRoleAsync(user, Roles.Etudiant);

        _context.Etudiants.Add(new Etudiant
        {
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            Email = email,
            Telephone = model.Telephone.Trim(),
            DateNaissance = model.DateNaissance!.Value,
            UserId = user.Id
        });
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
        return (user, new List<string>());
    }

    public async Task<EtudiantsIndexViewModel> ListerAsync(EtudiantsIndexViewModel filtre, int taillePage = 10)
    {
        var requete = _context.Etudiants.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            var mot = filtre.Recherche.Trim();
            requete = requete.Where(e => e.Nom.Contains(mot) || e.Prenom.Contains(mot)
                                      || e.Email.Contains(mot) || e.Telephone.Contains(mot));
        }

        var projection = requete
            .OrderBy(e => e.Nom).ThenBy(e => e.Prenom)
            .Select(e => new EtudiantListeItem
            {
                Id = e.Id,
                NomComplet = e.Prenom + " " + e.Nom,
                Email = e.Email,
                Telephone = e.Telephone,
                NbInscriptions = e.Inscriptions.Count,
                NbValidees = e.Inscriptions.Count(i => i.Statut == StatutInscription.Validee),
                ACompte = e.UserId != null
            });

        filtre.Etudiants = await ListePaginee<EtudiantListeItem>.CreerAsync(projection, filtre.Page, taillePage);
        return filtre;
    }

    public Task<Etudiant?> DetailsAsync(int id) =>
        _context.Etudiants.AsNoTracking()
            .Include(e => e.Inscriptions.OrderByDescending(i => i.DateInscription))
                .ThenInclude(i => i.Formation)
            .Include(e => e.Evaluations)
                .ThenInclude(ev => ev.Formation)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);

    public Task<EtudiantFormViewModel?> FormulaireModificationAsync(int id) =>
        _context.Etudiants.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EtudiantFormViewModel
            {
                Id = e.Id,
                Nom = e.Nom,
                Prenom = e.Prenom,
                Email = e.Email,
                Telephone = e.Telephone,
                DateNaissance = e.DateNaissance
            })
            .FirstOrDefaultAsync();

    public async Task<ResultatOperation> ModifierAsync(EtudiantFormViewModel model)
    {
        var etudiant = await _context.Etudiants.FindAsync(model.Id);
        if (etudiant == null)
        {
            return ResultatOperation.Echec("Étudiant introuvable.");
        }

        var email = model.Email.Trim();
        if (await _context.Etudiants.AnyAsync(e => e.Email == email && e.Id != model.Id))
        {
            return ResultatOperation.Echec($"Un autre étudiant utilise déjà l'email {email}.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var erreur = await _userManager.ChangerEmailAsync(etudiant.UserId, etudiant.Email, email);
        if (erreur != null)
        {
            return ResultatOperation.Echec(erreur);
        }

        etudiant.Nom = model.Nom.Trim();
        etudiant.Prenom = model.Prenom.Trim();
        etudiant.Email = email;
        etudiant.Telephone = model.Telephone.Trim();
        etudiant.DateNaissance = model.DateNaissance!.Value;
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
        return ResultatOperation.Ok($"Étudiant {etudiant.Prenom} {etudiant.Nom} modifié.", etudiant.Id);
    }

    // Supprime le profil (ses inscriptions et avis partent en cascade) et son compte de connexion.
    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var etudiant = await _context.Etudiants.FindAsync(id);
        if (etudiant == null)
        {
            return ResultatOperation.Echec("Étudiant introuvable.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var userId = etudiant.UserId;
        _context.Etudiants.Remove(etudiant);
        await _context.SaveChangesAsync();

        if (userId != null && await _userManager.FindByIdAsync(userId) is { } user)
        {
            await _userManager.DeleteAsync(user);
        }

        await transaction.CommitAsync();
        return ResultatOperation.Ok($"Étudiant {etudiant.Prenom} {etudiant.Nom} supprimé.");
    }
}
