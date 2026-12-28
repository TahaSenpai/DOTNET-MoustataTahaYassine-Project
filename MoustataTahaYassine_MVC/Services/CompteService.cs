using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Services;

public interface ICompteService
{
    Task<(Utilisateur? User, List<string> Erreurs)> CreerAsync(string email, string motDePasse, string role);
    Task<(Utilisateur? User, string? Erreur)> VerifierConnexionAsync(string email, string motDePasse);
    Task<string?> ChangerEmailAsync(string? userId, string nouvelEmail);
    Task SupprimerAsync(string? userId);
}

// Gère les comptes de connexion (table Utilisateurs).
// Le cookie, lui, est créé par AccountController.
public class CompteService : ICompteService
{
    private const int MaxEchecs = 5;
    private static readonly TimeSpan DureeBlocage = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _context;

    public CompteService(AppDbContext context)
    {
        _context = context;
    }

    // Renvoie le compte créé, ou null avec la liste des erreurs à afficher.
    public async Task<(Utilisateur? User, List<string> Erreurs)> CreerAsync(string email, string motDePasse, string role)
    {
        email = email.Trim();
        var erreurs = VerifierRegles(motDePasse);
        if (await _context.Utilisateurs.AnyAsync(u => u.Email == email))
        {
            erreurs.Add($"L'email {email} est déjà utilisé.");
        }
        if (erreurs.Count > 0)
        {
            return (null, erreurs);
        }

        var user = new Utilisateur
        {
            Email = email,
            MotDePasseHash = MotDePasseHasher.Hacher(motDePasse),
            Role = role
        };
        _context.Utilisateurs.Add(user);
        await _context.SaveChangesAsync();
        return (user, erreurs);
    }

    // Vérifie l'email et le mot de passe. Après 5 échecs, le compte est bloqué 5 minutes.
    public async Task<(Utilisateur? User, string? Erreur)> VerifierConnexionAsync(string email, string motDePasse)
    {
        // Message volontairement général : on ne dit pas si c'est l'email ou le mot de passe qui est faux
        const string incorrect = "Email ou mot de passe incorrect.";
        const string bloque = "Trop de tentatives échouées : votre compte est bloqué pendant 5 minutes.";

        email = email.Trim();
        var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null)
        {
            return (null, incorrect);
        }

        if (user.BloqueJusqua > DateTime.UtcNow)
        {
            return (null, bloque);
        }

        if (!MotDePasseHasher.Verifier(motDePasse, user.MotDePasseHash))
        {
            user.EchecsConnexion++;
            var vientDEtreBloque = user.EchecsConnexion >= MaxEchecs;
            if (vientDEtreBloque)
            {
                user.EchecsConnexion = 0;
                user.BloqueJusqua = DateTime.UtcNow.Add(DureeBlocage);
            }
            await _context.SaveChangesAsync();
            return (null, vientDEtreBloque ? bloque : incorrect);
        }

        // Connexion réussie : on remet le compteur à zéro
        user.EchecsConnexion = 0;
        user.BloqueJusqua = null;
        await _context.SaveChangesAsync();
        return (user, null);
    }

    // L'email sert d'identifiant de connexion : quand l'email d'un profil change,
    // on change aussi celui du compte. Renvoie un message d'erreur, ou null si tout va bien.
    public async Task<string?> ChangerEmailAsync(string? userId, string nouvelEmail)
    {
        var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null || user.Email == nouvelEmail)
        {
            return null;
        }

        if (await _context.Utilisateurs.AnyAsync(u => u.Email == nouvelEmail && u.Id != userId))
        {
            return $"L'email {nouvelEmail} est déjà utilisé.";
        }

        user.Email = nouvelEmail;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task SupprimerAsync(string? userId)
    {
        var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null)
        {
            _context.Utilisateurs.Remove(user);
            await _context.SaveChangesAsync();
        }
    }

    private static List<string> VerifierRegles(string motDePasse)
    {
        var erreurs = new List<string>();
        if (motDePasse.Length < 8)
        {
            erreurs.Add("Le mot de passe doit contenir au moins 8 caractères.");
        }
        if (!motDePasse.Any(char.IsDigit))
        {
            erreurs.Add("Le mot de passe doit contenir au moins un chiffre.");
        }
        if (!motDePasse.Any(char.IsUpper))
        {
            erreurs.Add("Le mot de passe doit contenir au moins une majuscule.");
        }
        if (!motDePasse.Any(char.IsLower))
        {
            erreurs.Add("Le mot de passe doit contenir au moins une minuscule.");
        }
        return erreurs;
    }
}
