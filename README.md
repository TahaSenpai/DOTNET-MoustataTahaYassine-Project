# Plateforme de gestion d'un centre de formation

Projet .NET de Moustata Taha Yassine : application ASP.NET Core MVC (.NET 10) pour gérer les formations, les formateurs, les étudiants et leurs inscriptions, avec un accès selon le rôle (Admin, Formateur, Étudiant).

## Technologies
- ASP.NET Core MVC (.NET 10)
- Entity Framework Core 10 (Code First, migrations)
- SQL Server LocalDB (`DB_MoustataTahaYassine`)
- ASP.NET Identity (connexion, inscription, rôles)
- Bootstrap 5

## Lancer le projet
1. Ouvrir `MoustataTahaYassine_Solution.slnx` dans Visual Studio.
2. Lancer l'application (F5). Au démarrage, la base est créée ou mise à jour automatiquement, et les rôles ainsi qu'un compte Admin de test sont créés.

## Avancement
- [x] Entités, DbContext, migrations
- [x] Rôles et compte Admin créés au démarrage
- [x] Login / Register / Logout avec ViewModels
- [ ] CRUD des formations, formateurs, étudiants et inscriptions
- [ ] Tableau de bord et graphiques
- [ ] Chatbot
