using System.ClientModel;
using Azure.AI.OpenAI;
using Microsoft.Extensions.Options;
using MoustataTahaYassine_MVC.Entity;
using OpenAI.Chat;

namespace MoustataTahaYassine_MVC.Services.Chatbot;

// Appelle un modèle déployé sur Azure OpenAI (SDK officiel Azure.AI.OpenAI).
// Enregistré en Singleton : le client HTTP est créé une seule fois et réutilisé.
public class AzureOpenAIAssistant : IAssistantIA
{
    private readonly AzureOpenAIOptions _options;
    private readonly ILogger<AzureOpenAIAssistant> _logger;
    private readonly ChatClient? _chatClient;

    public AzureOpenAIAssistant(IOptions<AzureOpenAIOptions> options, ILogger<AzureOpenAIAssistant> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (_options.EstConfigure)
        {
            var client = new AzureOpenAIClient(new Uri(_options.Endpoint!), new ApiKeyCredential(_options.ApiKey!));
            _chatClient = client.GetChatClient(_options.Deployment);
        }
        else
        {
            _logger.LogInformation("Azure OpenAI n'est pas configuré : le chatbot fonctionnera en mode hors ligne.");
        }
    }

    public bool EstDisponible => _chatClient != null;

    public async Task<string?> RepondreAsync(string instructions, IReadOnlyList<MessageChat> historique,
        string question, CancellationToken annulation = default)
    {
        if (_chatClient == null)
        {
            return null;
        }

        // Instructions système + derniers échanges + nouvelle question
        var messages = new List<ChatMessage> { new SystemChatMessage(instructions) };
        foreach (var m in historique)
        {
            messages.Add(m.Role == RoleMessage.Utilisateur
                ? new UserChatMessage(m.Contenu)
                : new AssistantChatMessage(m.Contenu));
        }
        messages.Add(new UserChatMessage(question));

        using var delai = CancellationTokenSource.CreateLinkedTokenSource(annulation);
        delai.CancelAfter(TimeSpan.FromSeconds(_options.DelaiSecondes));

        try
        {
            ChatCompletion reponse = await _chatClient.CompleteChatAsync(messages, cancellationToken: delai.Token);
            var texte = string.Concat(reponse.Content.Select(c => c.Text)).Trim();
            return string.IsNullOrEmpty(texte) ? null : texte;
        }
        catch (Exception ex) when (ex is ClientResultException or OperationCanceledException or HttpRequestException)
        {
            // On ne fait pas planter la page : le service appelant basculera sur le mode hors ligne.
            _logger.LogWarning(ex, "Échec de l'appel à Azure OpenAI.");
            return null;
        }
    }
}
