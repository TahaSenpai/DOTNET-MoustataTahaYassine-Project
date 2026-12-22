using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Services;

public interface ICategorieService
{
    Task<List<(Categorie Categorie, int NbFormations)>> ListerAsync();
    Task<Categorie?> TrouverAsync(int id);
    Task<ResultatOperation> EnregistrerAsync(Categorie categorie);
    Task<ResultatOperation> SupprimerAsync(int id);
}

public class CategorieService : ICategorieService
{
    private readonly AppDbContext _context;

    public CategorieService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<(Categorie Categorie, int NbFormations)>> ListerAsync()
    {
        var liste = await _context.Categories
            .OrderBy(c => c.Nom)
            .Select(c => new { Categorie = c, Nb = c.Formations.Count })
            .ToListAsync();
        return liste.Select(x => (x.Categorie, x.Nb)).ToList();
    }

    public Task<Categorie?> TrouverAsync(int id) =>
        _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

    // Crée (Id = 0) ou modifie une catégorie.
    public async Task<ResultatOperation> EnregistrerAsync(Categorie categorie)
    {
        categorie.Nom = categorie.Nom.Trim();

        var doublon = await _context.Categories
            .AnyAsync(c => c.Nom == categorie.Nom && c.Id != categorie.Id);
        if (doublon)
        {
            return ResultatOperation.Echec($"La catégorie « {categorie.Nom} » existe déjà.");
        }

        if (categorie.Id == 0)
        {
            _context.Categories.Add(categorie);
            await _context.SaveChangesAsync();
            return ResultatOperation.Ok($"Catégorie « {categorie.Nom} » créée.", categorie.Id);
        }

        var existante = await _context.Categories.FindAsync(categorie.Id);
        if (existante == null)
        {
            return ResultatOperation.Echec("Catégorie introuvable.");
        }

        existante.Nom = categorie.Nom;
        existante.Description = categorie.Description;
        existante.Icone = string.IsNullOrWhiteSpace(categorie.Icone) ? "journal-bookmark" : categorie.Icone.Trim();
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok($"Catégorie « {existante.Nom} » modifiée.", existante.Id);
    }

    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var categorie = await _context.Categories.FindAsync(id);
        if (categorie == null)
        {
            return ResultatOperation.Echec("Catégorie introuvable.");
        }

        // Les formations de cette catégorie deviennent « sans catégorie » (SetNull, voir AppDbContext).
        _context.Categories.Remove(categorie);
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok($"Catégorie « {categorie.Nom} » supprimée.");
    }
}
