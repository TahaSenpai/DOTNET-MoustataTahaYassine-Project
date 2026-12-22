namespace MoustataTahaYassine_MVC.Services;

// Résultat d'une opération métier : réussite ou échec, avec un message à afficher.
// Les services renvoient ce résultat au lieu de lever des exceptions pour les cas prévus
// (doublon, formation complète, suppression interdite...).
public record ResultatOperation(bool Succes, string Message, int? Id = null)
{
    public static ResultatOperation Ok(string message, int? id = null) => new(true, message, id);
    public static ResultatOperation Echec(string message) => new(false, message);
}
