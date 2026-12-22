using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.Data;

// Exécuté au démarrage de l'application (voir Program.cs) :
// 1. met la base à jour (migrations),
// 2. crée les 3 rôles et le compte Admin,
// 3. en Développement uniquement, remplit une base vide avec des données de démonstration.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, IWebHostEnvironment env)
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
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await CreerCompteAsync(userManager, adminEmail, adminPassword, Roles.Admin);
        }

        // 3. Données de démonstration
        if (env.IsDevelopment() && config.GetValue<bool>("DemoData:Active") && !await db.Formations.AnyAsync())
        {
            await SeedDemoAsync(db, userManager, config);
        }
    }

    private static async Task<IdentityUser> CreerCompteAsync(UserManager<IdentityUser> userManager,
        string email, string motDePasse, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var resultat = await userManager.CreateAsync(user, motDePasse);
            if (!resultat.Succeeded)
            {
                var erreurs = string.Join(", ", resultat.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Création du compte {email} impossible : {erreurs}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }

    private static async Task SeedDemoAsync(AppDbContext db, UserManager<IdentityUser> userManager, IConfiguration config)
    {
        var aleatoire = new Random(2026); // graine fixe : mêmes données à chaque création de la base
        var maintenant = DateTime.Now;

        // ---------- Catégories ----------
        var web = new Categorie { Nom = "Développement Web", Icone = "code-slash", Description = "Créer des sites et des applications web modernes." };
        var data = new Categorie { Nom = "Data & IA", Icone = "cpu", Description = "Analyse de données, machine learning et intelligence artificielle." };
        var cyber = new Categorie { Nom = "Cybersécurité", Icone = "shield-lock", Description = "Protéger les systèmes, les réseaux et les applications." };
        var cloud = new Categorie { Nom = "Cloud & DevOps", Icone = "cloud-check", Description = "Déployer et automatiser dans le cloud." };
        var design = new Categorie { Nom = "Design & UX", Icone = "palette", Description = "Concevoir des interfaces utiles et agréables." };
        var gestion = new Categorie { Nom = "Gestion de projet", Icone = "kanban", Description = "Piloter des projets et des équipes avec les méthodes agiles." };
        db.Categories.AddRange(web, data, cyber, cloud, design, gestion);

        // ---------- Formateurs (avec un compte de connexion) ----------
        var motDePasseFormateur = config["DemoData:FormateurPassword"] ?? throw new InvalidOperationException("DemoData:FormateurPassword manquant.");
        async Task<Formateur> NouveauFormateur(string prenom, string nom, string specialite)
        {
            var email = $"{Simplifier(prenom)}.{Simplifier(nom)}@formation.local";
            var user = await CreerCompteAsync(userManager, email, motDePasseFormateur, Roles.Formateur);
            var f = new Formateur { Prenom = prenom, Nom = nom, Email = email, Specialite = specialite, UserId = user.Id };
            db.Formateurs.Add(f);
            return f;
        }

        var karim = await NouveauFormateur("Karim", "Alaoui", "Développement .NET");
        var salma = await NouveauFormateur("Salma", "Bennani", "Data Science & IA");
        var youssef = await NouveauFormateur("Youssef", "El Idrissi", "Sécurité informatique");
        var nadia = await NouveauFormateur("Nadia", "Tazi", "Cloud & DevOps");
        var omar = await NouveauFormateur("Omar", "Chraibi", "UX Design & Agilité");

        // ---------- Formations ----------
        Formation NouvelleFormation(string intitule, string description, Categorie cat, Formateur fo,
            NiveauFormation niveau, int heures, decimal prix, int capacite, int creeIlYaJours) => new()
        {
            Intitule = intitule, Description = description, Categorie = cat, Formateur = fo, Niveau = niveau,
            DureeEnHeures = heures, Prix = prix, CapaciteMax = capacite, DateCreation = maintenant.AddDays(-creeIlYaJours)
        };

        var formations = new List<Formation>
        {
            NouvelleFormation("Développement Web avec ASP.NET Core MVC",
                "Concevez une application web complète avec ASP.NET Core MVC, Entity Framework Core et SQL Server : architecture MVC, migrations, authentification avec Identity, rôles et bonnes pratiques de sécurité. Projet fil rouge de bout en bout.",
                web, karim, NiveauFormation.Intermediaire, 60, 4500, 20, 170),
            NouvelleFormation("Les bases du HTML, CSS et JavaScript",
                "Première étape pour devenir développeur web : structure d'une page en HTML, mise en forme et responsive design en CSS, interactions en JavaScript. Idéal pour débuter sans aucun prérequis.",
                web, karim, NiveauFormation.Debutant, 30, 1800, 25, 160),
            NouvelleFormation("Python pour la Data Science",
                "Manipulez et visualisez des données avec Python, Pandas et Matplotlib. Nettoyage de jeux de données réels, statistiques descriptives et premiers tableaux de bord.",
                data, salma, NiveauFormation.Debutant, 40, 3200, 20, 150),
            NouvelleFormation("Machine Learning appliqué",
                "Régression, classification, arbres de décision et évaluation des modèles avec scikit-learn. Vous construisez un modèle prédictif complet, de la préparation des données à la mise en production.",
                data, salma, NiveauFormation.Avance, 50, 5200, 15, 120),
            NouvelleFormation("IA générative et prompt engineering",
                "Comprendre les grands modèles de langage, rédiger des prompts efficaces et intégrer un assistant IA (Azure OpenAI) dans une application, avec ses limites et ses risques.",
                data, salma, NiveauFormation.Intermediaire, 20, 2500, 25, 40),
            NouvelleFormation("Sécurité des applications web (OWASP)",
                "Les 10 risques majeurs de l'OWASP expliqués par la pratique : injections SQL, XSS, CSRF, failles d'authentification. Vous apprenez à les détecter et à les corriger.",
                cyber, youssef, NiveauFormation.Intermediaire, 35, 3800, 18, 140),
            NouvelleFormation("Ethical hacking : tests d'intrusion",
                "Méthodologie d'un test d'intrusion : reconnaissance, scan, exploitation et rapport. Travaux pratiques en laboratoire isolé avec Kali Linux, Nmap et Metasploit.",
                cyber, youssef, NiveauFormation.Avance, 45, 5500, 12, 100),
            NouvelleFormation("Microsoft Azure : les fondamentaux",
                "Les services clés d'Azure (calcul, stockage, réseau, identité), la tarification et la gouvernance. Prépare à la certification AZ-900.",
                cloud, nadia, NiveauFormation.Debutant, 24, 2200, 25, 90),
            NouvelleFormation("Docker et Kubernetes en pratique",
                "Conteneurisez vos applications avec Docker, orchestrez-les avec Kubernetes et automatisez leur déploiement avec une chaîne CI/CD.",
                cloud, nadia, NiveauFormation.Intermediaire, 40, 4200, 16, 75),
            NouvelleFormation("UX/UI Design avec Figma",
                "De la recherche utilisateur au prototype interactif : personas, parcours, wireframes, design system et tests utilisateurs, le tout dans Figma.",
                design, omar, NiveauFormation.Debutant, 30, 2600, 20, 60),
            NouvelleFormation("Gestion de projet Agile avec Scrum",
                "Rôles, événements et artefacts de Scrum, estimation, planification de sprints et pilotage avec Jira. Prépare à la certification PSM I.",
                gestion, omar, NiveauFormation.Debutant, 21, 1900, 30, 30)
        };
        db.Formations.AddRange(formations);

        // ---------- Sessions : une passée et deux à venir par formation (une salle par formation) ----------
        for (var i = 0; i < formations.Count; i++)
        {
            var salle = $"Salle {(char)('A' + i / 4)}{i % 4 + 1}";
            var premiere = maintenant.Date.AddDays(-14 + i * 2).AddHours(i % 2 == 0 ? 9 : 14);
            for (var n = 0; n < 3; n++)
            {
                var debut = premiere.AddDays(n * 10);
                db.Sessions.Add(new Session
                {
                    Formation = formations[i],
                    Titre = n == 0 ? "Lancement et prise en main" : n == 1 ? "Atelier pratique" : "Projet et évaluation",
                    Salle = salle,
                    DateDebut = debut,
                    DateFin = debut.AddHours(3)
                });
            }
        }

        // ---------- Étudiants ----------
        var etudiants = new List<Etudiant>();

        // Compte étudiant de test (pour se connecter pendant la démo)
        var emailTest = config["DemoData:EtudiantEmail"];
        var mdpTest = config["DemoData:EtudiantPassword"];
        if (!string.IsNullOrWhiteSpace(emailTest) && !string.IsNullOrWhiteSpace(mdpTest))
        {
            var userTest = await CreerCompteAsync(userManager, emailTest, mdpTest, Roles.Etudiant);
            var test = await db.Etudiants.FirstOrDefaultAsync(e => e.UserId == userTest.Id || e.Email == emailTest);
            if (test == null)
            {
                test = new Etudiant { Nom = "Test", Prenom = "Étudiant", Email = emailTest, Telephone = "0600000000", DateNaissance = new DateTime(2002, 5, 14) };
                db.Etudiants.Add(test);
            }
            test.UserId = userTest.Id;
            etudiants.Add(test);
        }

        var noms = new (string Prenom, string Nom)[]
        {
            ("Amine", "Berrada"), ("Imane", "Fassi"), ("Hamza", "Ouazzani"), ("Sara", "Lahlou"), ("Mehdi", "Kettani"),
            ("Khadija", "Amrani"), ("Ayoub", "Benjelloun"), ("Lina", "Squalli"), ("Reda", "Bouzid"), ("Yasmine", "Naciri"),
            ("Anas", "Tahiri"), ("Rim", "Belkadi"), ("Ilyas", "Sefrioui"), ("Hiba", "Zniber")
        };
        foreach (var (prenom, nom) in noms)
        {
            var e = new Etudiant
            {
                Prenom = prenom,
                Nom = nom,
                Email = $"{Simplifier(prenom)}.{Simplifier(nom)}@etudiant.local",
                Telephone = $"06{aleatoire.Next(10000000, 99999999)}",
                DateNaissance = new DateTime(aleatoire.Next(1995, 2006), aleatoire.Next(1, 13), aleatoire.Next(1, 28))
            };
            db.Etudiants.Add(e);
            etudiants.Add(e);
        }

        // ---------- Inscriptions (réparties sur les 6 derniers mois) et avis ----------
        var commentaires = new[]
        {
            "Formation très claire, le formateur prend le temps d'expliquer.",
            "Beaucoup de pratique, exactement ce que je cherchais.",
            "Contenu riche, rythme un peu soutenu mais très formateur.",
            "Excellent projet fil rouge, je me sens prêt pour le terrain.",
            "Bonne formation, j'aurais aimé un peu plus d'exercices.",
            "Supports de qualité et ambiance motivante.",
            null
        };

        var placesPrises = formations.ToDictionary(f => f, _ => 0);
        foreach (var etudiant in etudiants)
        {
            var estTest = etudiant.Email == emailTest;
            var choix = estTest
                ? new List<Formation> { formations[0], formations[2], formations[4] }
                : formations.OrderBy(_ => aleatoire.Next()).Take(aleatoire.Next(1, 4)).ToList();

            for (var k = 0; k < choix.Count; k++)
            {
                var formation = choix[k];
                if (placesPrises[formation] >= formation.CapaciteMax) continue;

                StatutInscription statut;
                if (estTest)
                {
                    statut = k < 2 ? StatutInscription.Validee : StatutInscription.EnAttente;
                }
                else
                {
                    var tirage = aleatoire.Next(100);
                    statut = tirage < 62 ? StatutInscription.Validee
                           : tirage < 82 ? StatutInscription.EnAttente
                           : tirage < 92 ? StatutInscription.Refusee
                           : StatutInscription.Annulee;
                }

                var date = estTest
                    ? maintenant.AddDays(-20 + k * 8)
                    : maintenant.AddDays(-aleatoire.Next(0, 175)).AddHours(-aleatoire.Next(0, 10));
                if (date < formation.DateCreation) date = formation.DateCreation.AddDays(aleatoire.Next(1, 10));
                if (date > maintenant) date = maintenant.AddHours(-aleatoire.Next(1, 48));

                db.Inscriptions.Add(new Inscription { Etudiant = etudiant, Formation = formation, Statut = statut, DateInscription = date });
                if (statut is StatutInscription.EnAttente or StatutInscription.Validee) placesPrises[formation]++;

                // Avis pour une partie des inscriptions validées
                // (le compte de test en a laissé un seul, pour pouvoir essayer d'en ajouter un).
                var donneAvis = estTest ? k == 0 : aleatoire.Next(100) < 65;
                if (statut == StatutInscription.Validee && donneAvis)
                {
                    db.Evaluations.Add(new Evaluation
                    {
                        Etudiant = etudiant,
                        Formation = formation,
                        Note = aleatoire.Next(100) < 75 ? aleatoire.Next(4, 6) : 3,
                        Commentaire = commentaires[aleatoire.Next(commentaires.Length)],
                        DateEvaluation = date.AddDays(aleatoire.Next(5, 20)) > maintenant ? maintenant : date.AddDays(aleatoire.Next(5, 20))
                    });
                }
            }
        }

        await db.SaveChangesAsync();
    }

    // « El Idrissi » -> « elidrissi » (pour fabriquer des emails de démo)
    private static string Simplifier(string texte) =>
        new string(texte.ToLowerInvariant()
            .Normalize(System.Text.NormalizationForm.FormD)
            .Where(char.IsAsciiLetterOrDigit)
            .ToArray());
}
