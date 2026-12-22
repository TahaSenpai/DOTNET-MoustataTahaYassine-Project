using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> ConstruireAsync();
    Task<HomeViewModel> AccueilAsync();
}

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;
    private readonly IFormationService _formations;

    public DashboardService(AppDbContext context, IFormationService formations)
    {
        _context = context;
        _formations = formations;
    }

    public async Task<DashboardViewModel> ConstruireAsync()
    {
        var model = new DashboardViewModel
        {
            NbFormations = await _context.Formations.CountAsync(),
            NbFormateurs = await _context.Formateurs.CountAsync(),
            NbEtudiants = await _context.Etudiants.CountAsync(),
            NbInscriptions = await _context.Inscriptions.CountAsync(),
            NbEnAttente = await _context.Inscriptions.CountAsync(i => i.Statut == StatutInscription.EnAttente),
            ChiffreAffaires = await _context.Inscriptions
                .Where(i => i.Statut == StatutInscription.Validee)
                .SumAsync(i => (decimal?)i.Formation!.Prix) ?? 0,
            NoteMoyenne = await _context.Evaluations.AverageAsync(e => (double?)e.Note),
            NbConversations = await _context.Conversations.CountAsync()
        };

        // Répartition par statut
        var parStatut = await _context.Inscriptions
            .GroupBy(i => i.Statut)
            .Select(g => new { g.Key, Nb = g.Count() })
            .ToListAsync();
        foreach (var statut in Enum.GetValues<StatutInscription>())
        {
            model.StatutsLabels.Add(statut.Nom());
            model.StatutsValeurs.Add(parStatut.FirstOrDefault(x => x.Key == statut)?.Nb ?? 0);
        }

        // Taux de validation sur les inscriptions traitées (validées + refusées)
        var validees = parStatut.FirstOrDefault(x => x.Key == StatutInscription.Validee)?.Nb ?? 0;
        var refusees = parStatut.FirstOrDefault(x => x.Key == StatutInscription.Refusee)?.Nb ?? 0;
        model.TauxValidation = validees + refusees == 0 ? 0 : Math.Round(100.0 * validees / (validees + refusees), 1);

        // Inscriptions des 6 derniers mois (y compris le mois en cours)
        var debut = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var dates = await _context.Inscriptions
            .Where(i => i.DateInscription >= debut)
            .Select(i => i.DateInscription)
            .ToListAsync();
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        for (var mois = debut; mois <= DateTime.Today; mois = mois.AddMonths(1))
        {
            model.MoisLabels.Add(fr.TextInfo.ToTitleCase(mois.ToString("MMM yyyy", fr)));
            model.InscriptionsParMois.Add(dates.Count(d => d.Year == mois.Year && d.Month == mois.Month));
        }

        // Formations par catégorie
        var parCategorie = await _context.Formations
            .GroupBy(f => f.Categorie != null ? f.Categorie.Nom : "Sans catégorie")
            .Select(g => new { Nom = g.Key, Nb = g.Count() })
            .OrderByDescending(x => x.Nb)
            .ToListAsync();
        model.CategoriesLabels = parCategorie.Select(x => x.Nom).ToList();
        model.CategoriesValeurs = parCategorie.Select(x => x.Nb).ToList();

        model.TopFormations = await _formations.PopulairesAsync(5);

        model.DernieresInscriptions = await _context.Inscriptions.AsNoTracking()
            .Include(i => i.Etudiant)
            .Include(i => i.Formation)
            .OrderByDescending(i => i.DateInscription)
            .Take(6)
            .ToListAsync();

        return model;
    }

    public async Task<HomeViewModel> AccueilAsync() => new()
    {
        NbFormations = await _context.Formations.CountAsync(),
        NbFormateurs = await _context.Formateurs.CountAsync(),
        NbEtudiants = await _context.Etudiants.CountAsync(),
        NbInscriptions = await _context.Inscriptions.CountAsync(),
        FormationsPopulaires = await _formations.PopulairesAsync(3),
        Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Nom).ToListAsync()
    };
}
