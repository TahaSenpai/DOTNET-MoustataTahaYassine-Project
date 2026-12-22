using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.Data;

// Exécuté au démarrage de l'application (voir Program.cs) :
// met la base à jour, puis crée les 3 rôles et un premier compte Admin s'ils n'existent pas encore.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();

        // 0. Applique les migrations en attente (équivaut à Update-Database)
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        // 1. Les rôles
        foreach (var role in Roles.Tous)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Le compte Admin (identifiants dans appsettings.Development.json, section "SeedAdmin")
        var adminEmail = config["SeedAdmin:Email"];
        var adminPassword = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return; // pas de configuration : on ne crée pas d'admin
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var resultat = await userManager.CreateAsync(admin, adminPassword);
            if (!resultat.Succeeded)
            {
                var erreurs = string.Join(", ", resultat.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Création de l'admin impossible : {erreurs}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roles.Admin);
        }
    }
}
