using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Services.Chatbot;

// Un modèle de langage capable de répondre à une question.
// Interface : on peut changer de fournisseur (Azure OpenAI aujourd'hui) sans toucher au reste.
public interface IAssistantIA
{
    bool EstDisponible { get; }

    // Renvoie la réponse, ou null si le service n'a pas pu répondre (non configuré, erreur réseau...).
    Task<string?> RepondreAsync(string instructions, IReadOnlyList<MessageChat> historique,
        string question, CancellationToken annulation = default);
}
