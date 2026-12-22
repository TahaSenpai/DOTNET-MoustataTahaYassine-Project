using System.ComponentModel.DataAnnotations;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.ViewModels;

// Message envoyé par le widget du chatbot (JSON).
public class ChatRequete
{
    public Guid? ConversationId { get; set; }

    [Required(ErrorMessage = "Le message est vide")]
    [StringLength(1000, ErrorMessage = "Le message ne doit pas dépasser 1000 caractères")]
    public string Message { get; set; } = string.Empty;
}

// Réponse renvoyée au widget (JSON).
public record ChatReponse(Guid ConversationId, string Reponse, string Source);

// Un message tel que renvoyé au widget pour réafficher l'historique.
public record ChatMessageDto(string Role, string Contenu, DateTime Date);

// Liste des conversations (Admin).
public class ConversationResume
{
    public Guid Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string? Utilisateur { get; set; }
    public int NbMessages { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime DateDernierMessage { get; set; }
}

public class ConversationsIndexViewModel
{
    public string? Recherche { get; set; }
    public int Page { get; set; } = 1;
    public ListePaginee<ConversationResume> Conversations { get; set; } = new();
    public int TotalMessages { get; set; }
    public int ReponsesIA { get; set; }
}

public class ConversationDetailsViewModel
{
    public Conversation Conversation { get; set; } = null!;
    public string? Utilisateur { get; set; }
}
