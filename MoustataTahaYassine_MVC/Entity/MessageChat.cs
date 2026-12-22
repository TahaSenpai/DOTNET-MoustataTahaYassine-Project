using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.Entity;

// Un message d'une conversation : question de l'utilisateur ou réponse de l'assistant.
public class MessageChat
{
    public int Id { get; set; }

    public RoleMessage Role { get; set; }

    [Required]
    [StringLength(4000)]
    public string Contenu { get; set; } = string.Empty;

    public DateTime DateEnvoi { get; set; } = DateTime.Now;

    // Indique si la réponse vient d'Azure OpenAI ou du mode hors ligne (réponses prévues).
    [StringLength(30)]
    public string? Source { get; set; }

    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
}

public enum RoleMessage
{
    Utilisateur,
    Assistant
}
