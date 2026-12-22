using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Entity;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Services.Chatbot;

public interface IChatbotService
{
    Task<ChatReponse> EnvoyerAsync(ChatRequete requete, string? userId, CancellationToken annulation = default);
    Task<List<ChatMessageDto>> HistoriqueAsync(Guid conversationId, string? userId);
    Task<ConversationsIndexViewModel> ListerConversationsAsync(ConversationsIndexViewModel filtre, int taillePage = 15);
    Task<ConversationDetailsViewModel?> ConversationAsync(Guid id);
    Task<ResultatOperation> SupprimerConversationAsync(Guid id);
    bool IAConnectee { get; }
}

// Orchestration du chatbot : retrouve la conversation, construit le contexte à partir de la base,
// interroge Azure OpenAI (ou le mode hors ligne) puis enregistre l'échange (historique).
public class ChatbotService : IChatbotService
{
    public const string SourceIA = "Azure OpenAI";
    public const string SourceHorsLigne = "Hors ligne";

    private readonly AppDbContext _context;
    private readonly IAssistantIA _ia;
    private readonly AzureOpenAIOptions _options;

    public ChatbotService(AppDbContext context, IAssistantIA ia, IOptions<AzureOpenAIOptions> options)
    {
        _context = context;
        _ia = ia;
        _options = options.Value;
    }

    public bool IAConnectee => _ia.EstDisponible;

    public async Task<ChatReponse> EnvoyerAsync(ChatRequete requete, string? userId, CancellationToken annulation = default)
    {
        var question = requete.Message.Trim();
        var conversation = await TrouverOuCreerConversationAsync(requete.ConversationId, userId);

        // Derniers échanges, pour que l'assistant garde le fil
        var historique = await _context.MessagesChat.AsNoTracking()
            .Where(m => m.ConversationId == conversation.Id)
            .OrderByDescending(m => m.DateEnvoi).ThenByDescending(m => m.Id)
            .Take(_options.MessagesHistorique)
            .ToListAsync(annulation);
        historique.Reverse();

        var contexte = await ConstruireContexteAsync(userId);

        var reponse = await _ia.RepondreAsync(contexte.VersInstructions(), historique, question, annulation);
        var source = SourceIA;
        if (reponse == null)
        {
            reponse = AssistantHorsLigne.Repondre(question, contexte);
            source = SourceHorsLigne;
        }

        var maintenant = DateTime.Now;
        if (historique.Count == 0)
        {
            conversation.Titre = Affichage.Extrait(question.ReplaceLineEndings(" "), 60);
        }
        conversation.DateDernierMessage = maintenant;

        _context.MessagesChat.AddRange(
            new MessageChat { ConversationId = conversation.Id, Role = RoleMessage.Utilisateur, Contenu = question, DateEnvoi = maintenant },
            new MessageChat { ConversationId = conversation.Id, Role = RoleMessage.Assistant, Contenu = Affichage.Extrait(reponse, 3900), DateEnvoi = maintenant.AddMilliseconds(1), Source = source });
        await _context.SaveChangesAsync(CancellationToken.None);

        return new ChatReponse(conversation.Id, reponse, source);
    }

    public async Task<List<ChatMessageDto>> HistoriqueAsync(Guid conversationId, string? userId)
    {
        var conversation = await _context.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conversation == null || !PeutAcceder(conversation, userId))
        {
            return new List<ChatMessageDto>();
        }

        return await _context.MessagesChat.AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.DateEnvoi).ThenBy(m => m.Id)
            .Select(m => new ChatMessageDto(m.Role == RoleMessage.Utilisateur ? "user" : "assistant", m.Contenu, m.DateEnvoi))
            .ToListAsync();
    }

    // ---------- Administration : historique des conversations ----------

    public async Task<ConversationsIndexViewModel> ListerConversationsAsync(ConversationsIndexViewModel filtre, int taillePage = 15)
    {
        var requete = _context.Conversations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            var mot = filtre.Recherche.Trim();
            requete = requete.Where(c => c.Titre.Contains(mot)
                                      || (c.User != null && c.User.Email!.Contains(mot))
                                      || c.Messages.Any(m => m.Contenu.Contains(mot)));
        }

        var projection = requete
            .OrderByDescending(c => c.DateDernierMessage)
            .Select(c => new ConversationResume
            {
                Id = c.Id,
                Titre = c.Titre,
                Utilisateur = c.User != null ? c.User.Email : null,
                NbMessages = c.Messages.Count,
                DateCreation = c.DateCreation,
                DateDernierMessage = c.DateDernierMessage
            });

        filtre.Conversations = await ListePaginee<ConversationResume>.CreerAsync(projection, filtre.Page, taillePage);
        filtre.TotalMessages = await _context.MessagesChat.CountAsync();
        filtre.ReponsesIA = await _context.MessagesChat.CountAsync(m => m.Source == SourceIA);
        return filtre;
    }

    public async Task<ConversationDetailsViewModel?> ConversationAsync(Guid id)
    {
        var conversation = await _context.Conversations.AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Messages.OrderBy(m => m.DateEnvoi).ThenBy(m => m.Id))
            .FirstOrDefaultAsync(c => c.Id == id);

        return conversation == null
            ? null
            : new ConversationDetailsViewModel { Conversation = conversation, Utilisateur = conversation.User?.Email };
    }

    public async Task<ResultatOperation> SupprimerConversationAsync(Guid id)
    {
        var conversation = await _context.Conversations.FindAsync(id);
        if (conversation == null)
        {
            return ResultatOperation.Echec("Conversation introuvable.");
        }

        _context.Conversations.Remove(conversation); // messages supprimés en cascade
        await _context.SaveChangesAsync();
        return ResultatOperation.Ok("Conversation supprimée.");
    }

    // ---------- Outils ----------

    // Une conversation de visiteur (UserId null) est accessible à qui connaît son identifiant (Guid
    // impossible à deviner) ; une conversation d'un compte n'est accessible qu'à ce compte.
    private static bool PeutAcceder(Conversation c, string? userId) => c.UserId == null || c.UserId == userId;

    private async Task<Conversation> TrouverOuCreerConversationAsync(Guid? id, string? userId)
    {
        if (id.HasValue)
        {
            var existante = await _context.Conversations.FirstOrDefaultAsync(c => c.Id == id.Value);
            if (existante != null && PeutAcceder(existante, userId))
            {
                // Un visiteur qui se connecte récupère sa conversation dans son compte.
                existante.UserId ??= userId;
                return existante;
            }
        }

        var conversation = new Conversation { UserId = userId };
        _context.Conversations.Add(conversation);
        return conversation;
    }

    private async Task<ContexteCatalogue> ConstruireContexteAsync(string? userId)
    {
        var formations = await _context.Formations.AsNoTracking()
            .OrderBy(f => f.Intitule)
            .Take(60)
            .Select(f => new FormationInfo(
                f.Id,
                f.Intitule,
                f.Description,
                f.Categorie != null ? f.Categorie.Nom : null,
                f.Niveau,
                f.DureeEnHeures,
                f.Prix,
                f.Formateur!.Prenom + " " + f.Formateur.Nom,
                f.Formateur.Specialite,
                f.CapaciteMax - f.Inscriptions.Count(i => i.Statut == StatutInscription.EnAttente || i.Statut == StatutInscription.Validee),
                f.Sessions.Where(s => s.DateDebut >= DateTime.Now).Min(s => (DateTime?)s.DateDebut),
                f.Evaluations.Average(e => (double?)e.Note)))
            .ToListAsync();

        var categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Nom).Select(c => c.Nom).ToListAsync();
        var formateurs = (await _context.Formateurs.AsNoTracking()
                .OrderBy(f => f.Nom)
                .Select(f => new { Nom = f.Prenom + " " + f.Nom, f.Specialite })
                .ToListAsync())
            .Select(f => (f.Nom, f.Specialite)).ToList();

        string? prenom = null, role = null;
        var mesInscriptions = new List<(string, StatutInscription)>();

        if (userId != null)
        {
            var etudiant = await _context.Etudiants.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId);
            if (etudiant != null)
            {
                prenom = etudiant.Prenom;
                role = "Étudiant";
                mesInscriptions = (await _context.Inscriptions.AsNoTracking()
                        .Where(i => i.EtudiantId == etudiant.Id)
                        .Select(i => new { i.Formation!.Intitule, i.Statut })
                        .ToListAsync())
                    .Select(i => (i.Intitule, i.Statut)).ToList();
            }
            else if (await _context.Formateurs.AsNoTracking().FirstOrDefaultAsync(f => f.UserId == userId) is { } formateur)
            {
                prenom = formateur.Prenom;
                role = "Formateur";
            }
            else
            {
                prenom = "Administrateur";
                role = "Admin";
            }
        }

        return new ContexteCatalogue
        {
            Formations = formations,
            Categories = categories,
            Formateurs = formateurs,
            Prenom = prenom,
            Role = role,
            MesInscriptions = mesInscriptions
        };
    }
}
