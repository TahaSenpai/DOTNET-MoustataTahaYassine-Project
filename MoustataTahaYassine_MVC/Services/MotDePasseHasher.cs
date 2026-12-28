using System.Security.Cryptography;

namespace MoustataTahaYassine_MVC.Services;

// Transforme un mot de passe en empreinte (hachage) avec l'algorithme PBKDF2.
// On ne peut pas retrouver le mot de passe à partir de l'empreinte.
// Format enregistré en base : "sel.empreinte" (en Base64).
public static class MotDePasseHasher
{
    private const int TailleSel = 16;
    private const int TailleEmpreinte = 32;
    private const int Iterations = 100_000; // rend chaque essai lent pour un pirate

    public static string Hacher(string motDePasse)
    {
        // Le sel est aléatoire : deux mots de passe identiques ont des empreintes différentes.
        var sel = RandomNumberGenerator.GetBytes(TailleSel);
        return $"{Convert.ToBase64String(sel)}.{Convert.ToBase64String(Calculer(motDePasse, sel))}";
    }

    public static bool Verifier(string motDePasse, string hash)
    {
        var parties = hash.Split('.');
        if (parties.Length != 2)
        {
            return false;
        }

        var sel = Convert.FromBase64String(parties[0]);
        var attendu = Convert.FromBase64String(parties[1]);

        // Comparaison en temps constant : la durée ne donne aucun indice à un pirate.
        return CryptographicOperations.FixedTimeEquals(Calculer(motDePasse, sel), attendu);
    }

    private static byte[] Calculer(string motDePasse, byte[] sel) =>
        Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, Iterations, HashAlgorithmName.SHA512, TailleEmpreinte);
}
