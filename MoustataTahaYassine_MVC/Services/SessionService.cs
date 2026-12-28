using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services;

public interface ISessionService
{
    Task<SessionFormViewModel?> NouveauFormulaireAsync(int formationId);
    Task<SessionFormViewModel?> FormulaireModificationAsync(int id);
    Task<ResultatOperation> EnregistrerAsync(SessionFormViewModel model);
    Task<ResultatOperation> SupprimerAsync(int id);
}

public class SessionService : ISessionService
{
    private readonly AppDbContext _context;

    public SessionService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SessionFormViewModel?> NouveauFormulaireAsync(int formationId)
    {
        var intitule = await _context.Formations
            .Where(f => f.Id == formationId)
            .Select(f => f.Intitule)
            .FirstOrDefaultAsync();
        if (intitule == null)
        {
            return null;
        }

        // Proposition par défaut : la semaine prochaine, de 9h à 12h.
        var debut = DateTime.Today.AddDays(7).AddHours(9);
        return new SessionFormViewModel
        {
            FormationId = formationId,
            FormationIntitule = intitule,
            DateDebut = debut,
            DateFin = debut.AddHours(3)
        };
    }

    public Task<SessionFormViewModel?> FormulaireModificationAsync(int id) =>
        _context.Sessions.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SessionFormViewModel
            {
                Id = s.Id,
                FormationId = s.FormationId,
                FormationIntitule = s.Formation!.Intitule,
                Titre = s.Titre,
                DateDebut = s.DateDebut,
                DateFin = s.DateFin,
                Salle = s.Salle
            })
            .FirstOrDefaultAsync();

    public async Task<ResultatOperation> EnregistrerAsync(SessionFormViewModel model)
    {
        if (!await _context.Formations.AnyAsync(f => f.Id == model.FormationId))
        {
            return ResultatOperation.Echec("Formation introuvable.");
        }

        // Une salle ne peut pas accueillir deux sessions qui se chevauchent.
        var conflit = await _context.Sessions
            .Where(s => s.Id != model.Id && s.Salle == model.Salle
                        && s.DateDebut < model.DateFin && model.DateDebut < s.DateFin)
            .Select(s => s.Formation!.Intitule + " (" + s.Titre + ")")
            .FirstOrDefaultAsync();
        if (conflit != null)
        {
            return ResultatOperation.Echec($"La salle « {model.Salle} » est déjà occupée sur ce créneau par : {conflit}.");
        }

        Session session;
        if (model.Id == 0)
        {
            session = new Session { FormationId = model.FormationId };
            _context.Sessions.Add(session);
        }
        else
        {
            var existante = await _context.Sessions.FindAsync(model.Id);
            if (existante == null)
            {
                return ResultatOperation.Echec("Session introuvable.");
            }
            session = existante;
        }

        session.Titre = model.Titre.Trim();
        session.Salle = model.Salle.Trim();
        session.DateDebut = model.DateDebut!.Value;
        session.DateFin = model.DateFin!.Value;

        await _context.SaveChangesAsync();
        return ResultatOperation.Ok(model.Id == 0 ? "Session planifiée." : "Session modifiée.", session.FormationId);
    }

    public async Task<ResultatOperation> SupprimerAsync(int id)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null)
        {
            return ResultatOperation.Echec("Session introuvable.");
        }

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok("Session supprimée.", session.FormationId);
    }
}
