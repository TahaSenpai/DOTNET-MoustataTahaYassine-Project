using Microsoft.AspNetCore.Identity;

namespace MoustataTahaYassine_MVC.Services;

// Opérations sur les comptes Identity partagées par les services Formateur et Etudiant.
public static class ComptesExtensions
{
    // L'email sert d'identifiant de connexion : quand l'email d'un profil change,
    // on change aussi l'email et le nom d'utilisateur du compte lié.
    // Renvoie un message d'erreur, ou null si tout s'est bien passé.
    public static async Task<string?> ChangerEmailAsync(this UserManager<IdentityUser> userManager,
        string? userId, string ancienEmail, string nouvelEmail)
    {
        if (userId == null || string.Equals(ancienEmail, nouvelEmail, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        var resultat = await userManager.SetEmailAsync(user, nouvelEmail);
        if (resultat.Succeeded)
        {
            resultat = await userManager.SetUserNameAsync(user, nouvelEmail);
        }

        return resultat.Succeeded ? null : string.Join(" ", resultat.Errors.Select(e => e.Description));
    }
}
