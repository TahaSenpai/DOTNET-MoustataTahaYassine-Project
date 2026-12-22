using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface IEvaluationService
{
    Task<ResultatOperation> EnregistrerAsync(string userId, EvaluationFormViewModel model);
    Task<ResultatOperation> SupprimerAsync(int id);
}

public class EvaluationService : IEvaluationService
{
    private readonly AppDbContext _context;

    public EvaluationService(AppDbContext context)
    {
        _context = context;
    }

    // Ajoute ou met à jour l'avis de l'étudiant connecté.
    // Seul un étudiant dont l'inscription a été validée peut donner un avis.
    public async Task<ResultatOperation> EnregistrerAsync(string userId, EvaluationFormViewModel model)
    {
        var etudiantId = await _context.Etudiants
            .Where(e => e.UserId == userId)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync();
        if (etudiantId == null)
        {
            return ResultatOperation.Echec("Seuls les étudiants peuvent donner un avis.");
        }

        var inscriptionValidee = await _context.Inscriptions.AnyAsync(i =>
            i.EtudiantId == etudiantId && i.FormationId == model.FormationId && i.Statut == StatutInscription.Validee);
        if (!inscriptionValidee)
        {
            return ResultatOperation.Echec("Vous pourrez donner votre avis une fois votre inscription validée.");
        }

        var evaluation = await _context.Evaluations
            .FirstOrDefaultAsync(e => e.EtudiantId == etudiantId && e.FormationId == model.FormationId);

        var nouvelle = evaluation == null;
        if (nouvelle)
        {
            evaluation = new Evaluation { EtudiantId = etudiantId.Value, FormationId = model.FormationId };
            _context.Evaluations.Add(evaluation);
        }

        evaluation!.Note = model.Note;
        evaluation.Commentaire = string.IsNullOrWhiteSpace(model.Commentaire) ? null : model.Commentaire.Trim();
        evaluation.DateEvaluation = DateTime.Now;

        await _context.SaveChangesAsync();
        return ResultatOperation.Ok(nouvelle ? "Merci pour votre avis !" : "Votre avis a été mis à jour.");
    }

    // Modération (Admin).
    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var evaluation = await _context.Evaluations.FindAsync(id);
        if (evaluation == null)
        {
            return ResultatOperation.Echec("Avis introuvable.");
        }

        _context.Evaluations.Remove(evaluation);
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok("Avis supprimé.", evaluation.FormationId);
    }
}
