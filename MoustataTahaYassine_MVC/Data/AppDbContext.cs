using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Models;

namespace MoustataTahaYassine_MVC.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Formateur> Formateurs { get; set; }
    public DbSet<Formation> Formations { get; set; }
    public DbSet<Etudiant> Etudiants { get; set; }
    public DbSet<Inscription> Inscriptions { get; set; }

    // Fluent API : configure ce que les Data Annotations ne peuvent pas exprimer
    // (comportement à la suppression, conversion de l'enum).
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
    }
}
