using System.Globalization;
using System.Text;
using MoustataTahaYassine_MVC.Models;

namespace MoustataTahaYassine_MVC.Services.Chatbot;

// Mode hors ligne : réponses construites à partir des mots-clés de la question
// et des vraies données de la base. Utilisé quand Azure OpenAI n'est pas configuré
// ou ne répond pas, pour que le chatbot fonctionne toujours (démo sans internet).
public static class AssistantHorsLigne
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string Repondre(string question, ContexteCatalogue ctx)
    {
        var q = Normaliser(question);

        // 1. Une formation précise est citée ? (un seul mot en commun ne suffit pas
        //    si la question cite aussi une catégorie : « les formations en data »)
        var (formation, score) = TrouverFormation(q, ctx);
        var categorie = ctx.Categories.FirstOrDefault(c => q.Contains(Normaliser(c)));
        if (formation != null && (score >= 2 || categorie == null) && !Contient(q, "liste", "toutes"))
        {
            return DecrireFormation(formation);
        }

        // 2. Une catégorie est citée ?
        if (categorie != null)
        {
            var liste = ctx.Formations.Where(f => f.Categorie == categorie).ToList();
            return liste.Count == 0
                ? $"Il n'y a pas encore de formation dans la catégorie **{categorie}**."
                : $"Formations en **{categorie}** :\n" + Lister(liste);
        }

        if (Contient(q, "bonjour", "salut", "bonsoir", "hello", "coucou", "salam", "hey"))
        {
            var prenom = ctx.Prenom != null ? $" {ctx.Prenom}" : "";
            return $"Bonjour{prenom} ! Je suis **Forma**, l'assistant de FormaPro. Je peux vous présenter nos formations, leurs prix et leurs dates, ou vous expliquer comment vous inscrire. Que souhaitez-vous savoir ?";
        }

        if (Contient(q, "merci"))
        {
            return "Avec plaisir ! N'hésitez pas si vous avez d'autres questions.";
        }

        if (Contient(q, "mes inscription", "mon inscription", "statut", "valide", "en attente"))
        {
            if (ctx.Prenom == null)
            {
                return "Connectez-vous pour suivre vos inscriptions : elles apparaissent dans **Mes inscriptions**, avec leur statut (en attente, validée, refusée ou annulée).";
            }
            if (ctx.MesInscriptions.Count == 0)
            {
                return "Vous n'avez encore aucune inscription. Parcourez le [catalogue](/Formations) et cliquez sur **S'inscrire** sur la formation qui vous intéresse.";
            }
            return "Vos inscriptions :\n" + string.Join("\n", ctx.MesInscriptions.Select(i => $"- {i.Formation} : **{i.Statut.Nom()}**"));
        }

        if (Contient(q, "inscri", "rejoindre", "compte", "candidat"))
        {
            return "Pour vous inscrire :\n- Créez un compte étudiant (bouton **Créer un compte**).\n- Ouvrez la formation choisie dans le [catalogue](/Formations) et cliquez sur **S'inscrire**.\n- Votre demande passe **En attente**, puis l'administration la valide. Vous suivez tout dans **Mes inscriptions**.";
        }

        if (Contient(q, "prix", "tarif", "cout", "combien", "cher", "payer", "budget"))
        {
            var moinsCheres = ctx.Formations.OrderBy(f => f.Prix).Take(5).ToList();
            return moinsCheres.Count == 0
                ? "Aucune formation n'est encore publiée."
                : "Voici nos tarifs (du moins cher au plus cher) :\n" + Lister(moinsCheres) +
                  (ctx.Formations.Count > 5 ? "\n\nToutes les formations sont dans le [catalogue](/Formations)." : "");
        }

        if (Contient(q, "session", "date", "quand", "planning", "horaire", "commence", "debut", "calendrier"))
        {
            var prochaines = ctx.Formations.Where(f => f.ProchaineSession.HasValue)
                .OrderBy(f => f.ProchaineSession).Take(5).ToList();
            return prochaines.Count == 0
                ? "Aucune session n'est planifiée pour le moment."
                : "Prochaines sessions :\n" + string.Join("\n", prochaines.Select(f =>
                    $"- [{f.Intitule}](/Formations/Details/{f.Id}) : {f.ProchaineSession!.Value.ToString("dddd d MMMM 'à' HH'h'mm", Fr)}"));
        }

        if (Contient(q, "formateur", "prof", "enseignant", "intervenant"))
        {
            return ctx.Formateurs.Count == 0
                ? "Notre équipe de formateurs sera bientôt présentée."
                : "Nos formateurs :\n" + string.Join("\n", ctx.Formateurs.Select(f => $"- **{f.Nom}** — {f.Specialite}"));
        }

        if (Contient(q, "debutant", "commencer", "conseil", "recommand", "choisir", "orientation", "quelle formation"))
        {
            var debutants = ctx.Formations.Where(f => f.Niveau == Entity.NiveauFormation.Debutant).Take(4).ToList();
            return debutants.Count == 0
                ? "Dites-moi le domaine qui vous intéresse et je vous oriente vers la bonne formation."
                : "Pour bien démarrer, voici nos formations de niveau **Débutant** :\n" + Lister(debutants) +
                  "\n\nDites-moi votre domaine et votre objectif, je vous conseillerai plus précisément.";
        }

        if (Contient(q, "formation", "catalogue", "cours", "propose", "domaine", "categorie", "liste"))
        {
            return $"Nous proposons **{ctx.Formations.Count} formations** dans {ctx.Categories.Count} domaines : {string.Join(", ", ctx.Categories)}.\n" +
                   Lister(ctx.Formations.Take(5).ToList()) +
                   "\n\nTout est dans le [catalogue](/Formations).";
        }

        if (Contient(q, "contact", "adresse", "telephone", "email", "joindre", "humain"))
        {
            return "Pour toute demande particulière, contactez l'administration du centre depuis votre espace, ou laissez votre question ici : je fais de mon mieux pour y répondre.";
        }

        return "Je n'ai pas bien compris votre question. Je peux vous aider sur :\n- le **catalogue** et les **prix** des formations\n- les **dates** des prochaines sessions\n- la façon de **s'inscrire**\n- le suivi de **vos inscriptions**";
    }

    private static string DecrireFormation(FormationInfo f)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"**{f.Intitule}** ({f.Categorie ?? "sans catégorie"})");
        sb.AppendLine($"- Niveau : {f.Niveau.Nom()} · Durée : {f.DureeEnHeures} h · Prix : {Affichage.Prix(f.Prix)}");
        sb.AppendLine($"- Formateur : {f.Formateur} ({f.Specialite})");
        sb.AppendLine($"- Places restantes : {(f.PlacesRestantes > 0 ? f.PlacesRestantes.ToString() : "complet")}");
        sb.AppendLine($"- Prochaine session : {f.ProchaineSession?.ToString("dddd d MMMM 'à' HH'h'mm", Fr) ?? "pas encore planifiée"}");
        if (f.NoteMoyenne.HasValue)
        {
            sb.AppendLine($"- Note des étudiants : {f.NoteMoyenne.Value.ToString("0.0", Fr)}/5");
        }
        sb.Append($"[Voir la formation](/Formations/Details/{f.Id})");
        return sb.ToString().ReplaceLineEndings("\n");
    }

    private static string Lister(List<FormationInfo> formations) =>
        string.Join("\n", formations.Select(f =>
            $"- [{f.Intitule}](/Formations/Details/{f.Id}) — {f.DureeEnHeures} h, **{Affichage.Prix(f.Prix)}**"));

    // Cherche la formation dont le plus de mots significatifs de l'intitulé apparaissent dans la question.
    private static (FormationInfo? Formation, int Score) TrouverFormation(string q, ContexteCatalogue ctx)
    {
        var motsQuestion = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        FormationInfo? meilleure = null;
        var meilleurScore = 0;

        foreach (var f in ctx.Formations)
        {
            var mots = Normaliser(f.Intitule).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(m => m.Length >= 3 && !MotsVides.Contains(m))
                .ToList();
            var score = mots.Count(motsQuestion.Contains);
            if (q.Contains(Normaliser(f.Intitule))) score += 10;

            if (score > meilleurScore)
            {
                meilleurScore = score;
                meilleure = f;
            }
        }

        return meilleurScore >= 1 ? (meilleure, meilleurScore) : (null, 0);
    }

    private static readonly HashSet<string> MotsVides = new()
    {
        "les", "des", "une", "pour", "avec", "dans", "par", "sur", "aux", "formation", "introduction", "initiation"
    };

    private static bool Contient(string texte, params string[] mots) => mots.Any(texte.Contains);

    // Minuscules, sans accents ni ponctuation : « Réseaux & Sécurité » -> « reseaux securite »
    private static string Normaliser(string texte)
    {
        var decompose = texte.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) || c == '#' || c == '+' ? c : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
