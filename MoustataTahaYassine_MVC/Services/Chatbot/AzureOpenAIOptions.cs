namespace MoustataTahaYassine_MVC.Services.Chatbot;

// Paramètres Azure OpenAI, lus dans la section "AzureOpenAI" de la configuration.
// La clé ne doit JAMAIS être écrite dans appsettings.json (dépôt public) :
// elle se met dans les User Secrets (voir README).
public class AzureOpenAIOptions
{
    public const string Section = "AzureOpenAI";

    // Ex. : https://mon-ressource.openai.azure.com/
    public string? Endpoint { get; set; }

    public string? ApiKey { get; set; }

    // Nom du déploiement créé dans Azure AI Foundry (ex. : gpt-4o-mini)
    public string? Deployment { get; set; }

    // Nombre de messages précédents envoyés au modèle pour garder le fil de la conversation.
    public int MessagesHistorique { get; set; } = 10;

    public int DelaiSecondes { get; set; } = 30;

    public bool EstConfigure =>
        !string.IsNullOrWhiteSpace(Endpoint)
        && !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(Deployment);
}
