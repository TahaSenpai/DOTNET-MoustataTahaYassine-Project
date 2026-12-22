using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Models;

// Petites aides d'affichage utilisées dans les vues.
public static class Affichage
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    // Devise affichée après les prix (configurable : "Application:Devise" dans appsettings.json).
    public static string Devise { get; set; } = "DH";

    public static string Prix(decimal prix) =>
        prix == 0 ? "Gratuit" : $"{prix.ToString(prix % 1 == 0 ? "N0" : "N2", Fr)} {Devise}";

    // Nom lisible d'une valeur d'enum, lu dans son attribut [Display(Name = "...")].
    public static string Nom(this Enum valeur)
    {
        var membre = valeur.GetType().GetMember(valeur.ToString()).FirstOrDefault();
        return membre?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? valeur.ToString();
    }

    public static string CouleurStatut(this StatutInscription statut) => statut switch
    {
        StatutInscription.Validee => "success",
        StatutInscription.EnAttente => "warning",
        StatutInscription.Refusee => "danger",
        _ => "secondary"
    };

    public static string IconeStatut(this StatutInscription statut) => statut switch
    {
        StatutInscription.Validee => "check-circle-fill",
        StatutInscription.EnAttente => "hourglass-split",
        StatutInscription.Refusee => "x-circle-fill",
        _ => "slash-circle"
    };

    public static string CouleurNiveau(this NiveauFormation niveau) => niveau switch
    {
        NiveauFormation.Debutant => "success",
        NiveauFormation.Intermediaire => "warning",
        _ => "danger"
    };

    public static string Initiales(string prenom, string nom) =>
        $"{(prenom.Length > 0 ? prenom[0] : ' ')}{(nom.Length > 0 ? nom[0] : ' ')}".Trim().ToUpperInvariant();

    // Texte raccourci avec « … » (cartes du catalogue).
    public static string Extrait(string texte, int longueur) =>
        texte.Length <= longueur ? texte : texte[..longueur].TrimEnd() + "…";
}
