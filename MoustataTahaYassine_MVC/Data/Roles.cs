namespace MoustataTahaYassine_MVC.Data;

// Noms des rôles en un seul endroit, pour éviter les fautes de frappe
// dans [Authorize(Roles = Roles.Admin)] par exemple.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Formateur = "Formateur";
    public const string Etudiant = "Etudiant";

    public static readonly string[] Tous = { Admin, Formateur, Etudiant };
}
