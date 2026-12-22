using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MoustataTahaYassine_MVC.Entity;

// Une conversation avec l'assistant (chatbot).
// L'identifiant est un Guid : un visiteur non connecté ne peut pas deviner
// l'identifiant de la conversation d'un autre visiteur.
public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [StringLength(100)]
    public string Titre { get; set; } = "Nouvelle conversation";

    [Display(Name = "Débutée le")]
    public DateTime DateCreation { get; set; } = DateTime.Now;

    [Display(Name = "Dernier message")]
    public DateTime DateDernierMessage { get; set; } = DateTime.Now;

    // Compte connecté, ou null pour un visiteur anonyme.
    public string? UserId { get; set; }
    public IdentityUser? User { get; set; }

    public List<MessageChat> Messages { get; set; } = new();
}
