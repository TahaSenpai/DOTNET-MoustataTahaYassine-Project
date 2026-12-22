using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Categorie> Categories { get; set; }
    public DbSet<Formateur> Formateurs { get; set; }
    public DbSet<Formation> Formations { get; set; }
    public DbSet<Session> Sessions { get; set; }
    public DbSet<Etudiant> Etudiants { get; set; }
    public DbSet<Inscription> Inscriptions { get; set; }
    public DbSet<Evaluation> Evaluations { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<MessageChat> MessagesChat { get; set; }

    // Fluent API : configure ce que les Data Annotations ne peuvent pas exprimer
    // (comportement à la suppression, conversion des enums).
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Obligatoire en premier : configure les tables d'Identity.
        base.OnModelCreating(builder);

        // On ne peut pas supprimer un formateur qui a encore des formations.
        builder.Entity<Formation>()
            .HasOne(f => f.Formateur)
            .WithMany(fo => fo.Formations)
            .HasForeignKey(f => f.FormateurId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supprimer une catégorie laisse ses formations « sans catégorie ».
        builder.Entity<Formation>()
            .HasOne(f => f.Categorie)
            .WithMany(c => c.Formations)
            .HasForeignKey(f => f.CategorieId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Formation>()
            .Property(f => f.Niveau)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Les sessions appartiennent à leur formation.
        builder.Entity<Session>()
            .HasOne(s => s.Formation)
            .WithMany(f => f.Sessions)
            .HasForeignKey(s => s.FormationId)
            .OnDelete(DeleteBehavior.Cascade);

        // On ne peut pas supprimer une formation qui a encore des inscrits.
        builder.Entity<Inscription>()
            .HasOne(i => i.Formation)
            .WithMany(f => f.Inscriptions)
            .HasForeignKey(i => i.FormationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supprimer un étudiant supprime aussi ses inscriptions.
        builder.Entity<Inscription>()
            .HasOne(i => i.Etudiant)
            .WithMany(e => e.Inscriptions)
            .HasForeignKey(i => i.EtudiantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Le statut est enregistré en texte ("EnAttente", "Validee"...) et non en nombre,
        // pour que la base reste lisible.
        builder.Entity<Inscription>()
            .Property(i => i.Statut)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Évaluations : supprimées avec l'étudiant. Côté formation, Restrict
        // (SQL Server refuse deux chemins de cascade vers la même table).
        builder.Entity<Evaluation>()
            .HasOne(e => e.Etudiant)
            .WithMany(et => et.Evaluations)
            .HasForeignKey(e => e.EtudiantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Evaluation>()
            .HasOne(e => e.Formation)
            .WithMany(f => f.Evaluations)
            .HasForeignKey(e => e.FormationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Si un compte est supprimé, le profil reste mais n'est plus lié à un compte.
        builder.Entity<Etudiant>()
            .HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Formateur>()
            .HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Chatbot : supprimer un compte supprime ses conversations,
        // et supprimer une conversation supprime ses messages.
        builder.Entity<Conversation>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Conversation>()
            .HasIndex(c => c.UserId);

        builder.Entity<MessageChat>()
            .HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageChat>()
            .Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(20);
    }
}
